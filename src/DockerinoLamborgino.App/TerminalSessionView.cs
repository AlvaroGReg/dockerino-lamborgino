using System.Text;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using DockerinoLamborgino.Core;
using DockerinoLamborgino.Terminal;
using EasyWindowsTerminalControl;
using EasyWindowsTerminalControl.Internals;
using Microsoft.Terminal.Wpf;

namespace DockerinoLamborgino.App;

public enum TerminalSessionState
{
    Starting,
    Running,
    Exited,
    Failed,
    Stopped
}

/// <summary>A single-use terminal session. Start and Stop must be called on its dispatcher.</summary>
public sealed class TerminalSessionView : UserControl, IDisposable
{
    private readonly EasyTerminalControl _terminal = new();
    private readonly object _outputLock = new();
    private readonly StringBuilder _earlyOutput = new();
    public SessionOutputHistory OutputHistory { get; } = new();
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> _startup = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private GuardedFactory? _factory;
    private TermPTY? _term;
    private Task? _run;
    private DispatcherTimer? _timer;
    private Window? _window;
    private bool _connected;
    private bool _started;
    private bool _isStopped;
    private TerminalCommandSequence? _sequence;
    private HwndHost? _terminalHost;
    private readonly TerminalAppearance? _appearance;
    private bool _appearanceApplied;

    public TerminalSessionView() : this(null) { }

    internal TerminalSessionView(TerminalAppearance? appearance)
    {
        _appearance = appearance;
        // EasyWindowsTerminalControl does not override Windows Terminal's
        // historySize setting, whose default is 9001 scrollback lines.
        _terminal.StartupCommandLine = "pwsh.exe -NoLogo -NoProfile -NoExit";
        _terminal.DisconnectConPTYTerm();
        Content = _terminal;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        _terminal.Terminal.Loaded += OnTerminalLoaded;
        _terminal.Terminal.LayoutUpdated += OnTerminalLayoutUpdated;
    }

    public event Action<string>? StatusChanged;
    public event Action<TerminalSessionState>? StateChanged;
    public event Action? UserInteracted;
    public string Status { get; private set; } = "Ready";
    public TerminalSessionState? State { get; private set; }
    public int? ExitCode { get; private set; }
    public Task<bool> Startup => _startup.Task;
    public string? WorkingDirectory
    {
        get => _terminal.WorkingDirectory;
        set
        {
            Dispatcher.VerifyAccess();
            if (_started || _isStopped)
                throw new InvalidOperationException("The working directory must be set before the terminal starts.");
            _terminal.WorkingDirectory = value;
        }
    }

    /// <summary>
    /// Configures a single PowerShell session before Start. Results are reported on
    /// the dispatcher; execution stops after the first nonzero result.
    /// </summary>
    public void ConfigureCommands(IEnumerable<string> commands, string workingDirectory, Guid? sessionId = null, string? pipeName = null)
    {
        Dispatcher.VerifyAccess();
        if (_started || _isStopped || _sequence is not null)
            throw new InvalidOperationException("The session is already configured or started.");
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);
        var steps = commands.ToArray();
        if (steps.Length == 0 || steps.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("At least one nonempty command is required.", nameof(commands));
        var sequence = new TerminalCommandSequence(steps, sessionId, pipeName);
        _sequence = sequence;
        _terminal.WorkingDirectory = workingDirectory;
        _terminal.StartupCommandLine = sequence.CommandLine;
    }

    /// <summary>Completes with executed step results, including the first failure, or faults if the channel fails.</summary>
    public Task<IReadOnlyList<int>>? CommandResults => _sequence?.Completion;
    public event Action<int, int>? CommandCompleted;

    public void Start()
    {
        Dispatcher.VerifyAccess();
        if (_started || _isStopped) return;
        _started = true;
        SetState(TerminalSessionState.Starting, "Starting terminal...");
        // A status subscriber may synchronously stop the session.
        if (_isStopped) return;
        StartCore();
    }

    private async void StartCore()
    {
        try
        {
            _factory = new GuardedFactory();
            var drainingTerm = new DrainingTerminal();
            _term = drainingTerm;
            var term = _term;
            var factory = _factory;
            term.InterceptOutputToUITerminal = (ref Span<char> output) =>
            {
                lock (_outputLock)
                {
                    OutputHistory.Append(output);
                    if (!_connected)
                    {
                        _earlyOutput.Append(output);
                        output = Span<char>.Empty;
                    }
                }
            };
            term.TermReady += (_, _) => _ready.TrySetResult();
            var command = _terminal.StartupCommandLine;
            var directory = _terminal.WorkingDirectory;
            if (_sequence is not null) _ = ObserveCommandsAsync(_sequence);
            var run = Task.Run(() => term.Start(command, logOutput: true, factory: drainingTerm.WrapFactory(factory), workingDirectory: directory));
            _run = run;
            // Observe errors even if Stop or the timeout wins the race.
            _ = run.ContinueWith(t =>
            {
                if (t.IsFaulted) _ready.TrySetException(t.Exception!.GetBaseException());
                else _ready.TrySetResult();
            }, TaskScheduler.Default);

            var winner = await Task.WhenAny(_ready.Task, _stopped.Task, Task.Delay(TimeSpan.FromSeconds(15)));
            if (_isStopped || winner == _stopped.Task) return;
            if (winner != _ready.Task) throw new TimeoutException("Terminal did not start within 15 seconds.");
            await _ready.Task;
            if (_isStopped) return;
            if (run.IsCompleted)
            {
                await run;
                UpdateProcessStatus();
                if (!_isStopped) Finish(TerminalSessionState.Failed, "Terminal ended before becoming ready.");
                return;
            }

            // The control must not attach until Start has created the process.
            _terminal.ConPTYTerm = term;
            ApplyAppearance();
            lock (_outputLock)
            {
                if (_earlyOutput.Length > 0) term.WriteToUITerminal(_earlyOutput.ToString());
                _earlyOutput.Clear();
                _connected = true;
            }
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _timer.Tick += OnTimer;
            _timer.Start();
            UpdateProcessStatus();
            _ = ObserveRunAsync(run);
        }
        catch (Exception exception)
        {
            if (!_isStopped) Finish(TerminalSessionState.Failed, $"Terminal failed: {exception.Message}");
        }
    }

    private async Task ObserveCommandsAsync(TerminalCommandSequence sequence)
    {
        try
        {
            await sequence.ReadResultsAsync((index, code) => Dispatcher.InvokeAsync(() =>
                CommandCompleted?.Invoke(index, code)).Task);
        }
        catch (Exception exception)
        {
            sequence.Fail(exception);
            if (!_isStopped) Finish(TerminalSessionState.Failed, $"Command sequence failed: {exception.Message}");
        }
    }

    private async Task ObserveRunAsync(Task run)
    {
        try
        {
            await run;
            if (!_isStopped)
            {
                UpdateProcessStatus();
                if (!_isStopped) Finish(TerminalSessionState.Failed, "Terminal ended unexpectedly.");
            }
        }
        catch (Exception exception)
        {
            if (!_isStopped) Finish(TerminalSessionState.Failed, $"Terminal failed: {exception.Message}");
        }
    }

    private void OnTimer(object? sender, EventArgs e) => UpdateProcessStatus();

    private void UpdateProcessStatus()
    {
        if (_isStopped) return;
        try
        {
            var process = _factory?.Process;
            if (process is null) return;
            if (process.HasExited)
            {
                ExitCode = process.ExitCode;
                Finish(TerminalSessionState.Exited, ExitCode is int code
                    ? $"Terminal exited (code {code})."
                    : "Terminal exited.");
            }
            else
                SetState(TerminalSessionState.Running, "Terminal running.");
        }
        catch (Exception exception)
        {
            Finish(TerminalSessionState.Failed, $"Terminal failed: {exception.Message}");
        }
    }

    public void Stop()
    {
        Dispatcher.VerifyAccess();
        if (!_isStopped) Finish(TerminalSessionState.Stopped, "Terminal stopped.");
    }

    public void Dispose() => Stop();

    private void Finish(TerminalSessionState state, string status)
    {
        if (_isStopped) return;
        _isStopped = true;
        _startup.TrySetResult(false);
        _stopped.TrySetResult();
        _sequence?.Stop();
        _timer?.Stop();
        if (_window is not null) _window.Closed -= OnWindowClosed;
        Loaded -= OnLoaded;
        Unloaded -= OnUnloaded;
        _terminal.Terminal.Loaded -= OnTerminalLoaded;
        _terminal.Terminal.LayoutUpdated -= OnTerminalLayoutUpdated;
        ComponentDispatcher.ThreadFilterMessage -= FilterTerminalTab;
        IsEnabled = false;
        var factory = _factory;
        var term = _term;
        var run = _run;
        // Close the job before reporting stop or allowing application exit.
        // This also serializes with a still-pending process creation.
        factory?.Dispose();
        _ = Task.Run(async () =>
        {
            // Let the terminal drain before its own Start method disposes the pipes.
            if (run is not null) await Task.WhenAny(_ready.Task, run).ConfigureAwait(false);
            try { term?.CloseStdinToApp(); } catch (Exception) { }
            try { if (run is not null) await run.ConfigureAwait(false); } catch (Exception) { }
            if (term is DrainingTerminal { ReaderError: { } error })
                OutputHistory.Fail(error);
            else
                OutputHistory.Complete();
        });
        SetState(state, status);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ComponentDispatcher.ThreadFilterMessage -= FilterTerminalTab;
        ComponentDispatcher.ThreadFilterMessage += FilterTerminalTab;
        var window = Window.GetWindow(this);
        if (window == _window) return;
        if (_window is not null) _window.Closed -= OnWindowClosed;
        _window = window;
        if (_window is not null) _window.Closed += OnWindowClosed;
    }

    private void OnTerminalLoaded(object sender, RoutedEventArgs e) => ApplyAppearance();
    private void OnTerminalLayoutUpdated(object? sender, EventArgs e) => ApplyAppearance();

    private void ApplyAppearance()
    {
        if (_appearanceApplied || _appearance is null || _term is null || _terminal.ConPTYTerm != _term ||
            !_terminal.Terminal.IsLoaded || PresentationSource.FromVisual(_terminal.Terminal) is null ||
            FindTerminalHost(_terminal) is not { Handle: var handle } || handle == IntPtr.Zero)
            return;
        if (_appearance == TerminalAppearance.Default)
        {
            // Preserve the unmodified control's cursor, selection, and palette.
            _appearanceApplied = true;
            _terminal.Terminal.LayoutUpdated -= OnTerminalLayoutUpdated;
            return;
        }

        static uint ConvertColor(string value) =>
            EasyTerminalControl.ColorToVal((Color)ColorConverter.ConvertFromString(value)!);
        var theme = new TerminalTheme
        {
            DefaultForeground = ConvertColor(_appearance.Foreground),
            DefaultBackground = ConvertColor(_appearance.Background),
            DefaultSelectionBackground = ConvertColor("#CCCCCC"),
            CursorStyle = CursorStyle.BlinkingBar,
            ColorTable =
            [
                0x0C0C0C, 0x1F0FC5, 0x0EA113, 0x009CC1, 0xDA3700, 0x981788, 0xDD963A, 0xCCCCCC,
                0x767676, 0x5648E7, 0x0CC616, 0xA5F1F9, 0xFF783B, 0x9E00B4, 0xD6D661, 0xF2F2F2
            ]
        };
        _terminal.FontFamilyWhenSettingTheme = new FontFamily(_appearance.FontFamily);
        _terminal.FontSizeWhenSettingTheme = _appearance.FontSize;
        _terminal.Theme = theme;
        // The pinned core's connection reset restores aliases to ANSI entries.
        // OSC 10/11 point them back to the separate default-color entries.
        static string OscColor(string value) => $"rgb:{value[1..3]}/{value[3..5]}/{value[5..7]}";
        _term.WriteToUITerminal($"\u001b]10;{OscColor(_appearance.Foreground)}\u001b\\\u001b]11;{OscColor(_appearance.Background)}\u001b\\");
        // Save those aliases as defaults for subsequent terminal resets.
        _terminal.Theme = theme;
        _appearanceApplied = true;
        _terminal.Terminal.LayoutUpdated -= OnTerminalLayoutUpdated;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ComponentDispatcher.ThreadFilterMessage -= FilterTerminalTab;
        _terminalHost = null;
    }

    private void FilterTerminalTab(ref MSG message, ref bool handled)
    {
        const int keyDown = 0x0100;
        const int keyUp = 0x0101;
        const int systemKeyDown = 0x0104;
        const int tab = 0x09;
        if (handled) return;
        _terminalHost ??= FindTerminalHost(_terminal);
        var handle = _terminalHost?.Handle ?? IntPtr.Zero;
        if (handle == IntPtr.Zero || (message.hwnd != handle && !IsChild(handle, message.hwnd))) return;

        // Native terminal input bypasses WPF mouse and keyboard routed events.
        // Do not treat motion, output, focus changes or clicks on a tab as input.
        if (message.message is keyDown or systemKeyDown or
            0x0201 or 0x0204 or 0x0207 or 0x020B)
            UserInteracted?.Invoke();

        if ((message.message != keyDown && message.message != keyUp) ||
            message.wParam != (IntPtr)tab || GetFocus() != handle || message.hwnd != handle) return;

        // WPF otherwise translates Tab into focus traversal before the native
        // terminal receives it. Deliver the original key message, including
        // scan code and modifier state, to the focused terminal HWND.
        SendMessage(handle, message.message, message.wParam, message.lParam);
        handled = true;
    }

    private static HwndHost? FindTerminalHost(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is HwndHost host) return host;
            var nested = FindTerminalHost(child);
            if (nested is not null) return nested;
        }
        return null;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetFocus();

    [DllImport("user32.dll")]
    private static extern bool IsChild(IntPtr parent, IntPtr child);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);

    private void OnWindowClosed(object? sender, EventArgs e) => Stop();

    private void SetState(TerminalSessionState state, string status)
    {
        if (state == TerminalSessionState.Running) _startup.TrySetResult(true);
        if (State == state && Status == status) return;
        State = state;
        Status = status;
        StateChanged?.Invoke(state);
        // A state subscriber can synchronously stop the session.
        if (State != state) return;
        StatusChanged?.Invoke(status);
    }

    private sealed class GuardedFactory : IProcessFactory, IDisposable
    {
        private readonly object _sync = new();
        private readonly JobObjectProcessFactory _inner = new();
        private bool _disposed;
        private TrackedProcess? _process;
        public TrackedProcess? Process => Volatile.Read(ref _process);

        public IProcess Start(string command, nuint attributes, PseudoConsole console, string? workingDirectory = null)
        {
            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                var process = new TrackedProcess(_inner.Start(command, attributes, console, workingDirectory));
                Volatile.Write(ref _process, process);
                return process;
            }
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed) return;
                _disposed = true;
                _inner.Dispose();
            }
        }
    }

    // TermPTY disposes its IProcess before Start returns. Retain diagnostics so
    // the dispatcher can still classify an exit after that disposal.
    private sealed class TrackedProcess : IProcess, JobObjectProcessFactory.IProcessDiagnostics
    {
        private readonly IProcess _inner;
        private readonly object _sync = new();
        private bool _disposed;
        private int? _exitCode;

        public TrackedProcess(IProcess inner) => _inner = inner;
        public int ProcessId => ((JobObjectProcessFactory.IProcessDiagnostics)_inner).ProcessId;
        public int? ExitCode
        {
            get
            {
                lock (_sync)
                {
                    if (!_disposed)
                        _exitCode = ((JobObjectProcessFactory.IProcessDiagnostics)_inner).ExitCode;
                    return _exitCode;
                }
            }
        }
        public bool HasExited => ExitCode.HasValue;
        public void WaitForExit() => _inner.WaitForExit();
        public void Kill(bool EntireProcessTree = false) => _inner.Kill(EntireProcessTree);
        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed) return;
                try { _exitCode = ((JobObjectProcessFactory.IProcessDiagnostics)_inner).ExitCode; }
                finally
                {
                    _disposed = true;
                    _inner.Dispose();
                }
            }
        }
    }
}
