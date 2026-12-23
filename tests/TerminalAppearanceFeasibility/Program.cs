using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using DockerinoLamborgino.App;
using EasyWindowsTerminalControl;
using Microsoft.Terminal.Wpf;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

internal static class Program
{
    private static readonly uint[] Campbell =
    [
        0x0C0C0C, 0x1F0FC5, 0x0EA113, 0x009CC1,
        0xDA3700, 0x981788, 0xDD963A, 0xCCCCCC,
        0x767676, 0x5648E7, 0x0CC616, 0xA5F1F9,
        0xFF783B, 0x9E00B4, 0xD6D661, 0xF2F2F2
    ];

    [STAThread]
    private static int Main()
    {
        var application = new System.Windows.Application();
        var session = new TerminalSessionView(new TerminalAppearance("custom", "Consolas", 12, "#E8D492", "#17324A"))
        {
            Visibility = Visibility.Collapsed
        };
        var window = new Window
        {
            Title = "Terminal appearance feasibility checks",
            Width = 800,
            Height = 500,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Topmost = true,
            Content = session
        };
        var result = 1;
        var failures = new List<string>();
        window.Loaded += async (_, _) =>
        {
            try
            {
                session.Start();
                await WaitUntil(() => session.State == TerminalSessionState.Running, "ConPTY startup");
                session.Visibility = Visibility.Visible;
                var easy = (EasyTerminalControl)session.Content;
                await WaitUntil(() => FindHost(easy) is { Handle: var handle } && handle != IntPtr.Zero &&
                    easy.Terminal.Rows > 0, "terminal HWND and layout");
                var host = FindHost(easy)!;
                window.Activate();
                Console.WriteLine($"Window=0x{new WindowInteropHelper(window).Handle.ToInt64():X}, foreground=0x{GetForegroundWindow().ToInt64():X}, host={host.ActualWidth:F0}x{host.ActualHeight:F0}.");

                var theme = new TerminalTheme
                {
                    DefaultForeground = ToValue("#E8D492"),
                    DefaultBackground = ToValue("#17324A"),
                    DefaultSelectionBackground = ToValue("#CCCCCC"),
                    CursorStyle = CursorStyle.BlinkingBar,
                    ColorTable = (uint[])Campbell.Clone()
                };
                var smallRows = easy.Terminal.Rows;
                var smallColumns = easy.Terminal.Columns;
                async Task Check(Func<Task> check)
                {
                    try { await check(); }
                    catch (Exception exception)
                    {
                        failures.Add(exception.Message);
                        Console.Error.WriteLine($"FAIL: {exception.Message}");
                    }
                }

                await Paint(easy, "\u001b[0m\u001b[2J\u001b[H");
                await Check(() => AssertPixel(host, "#17324A", "production adapter default background"));
                // Fill the viewport with an ANSI background. Sample well away
                // from the cursor and edges to avoid text antialiasing.
                string[] ansiColors =
                [
                    "#0C0C0C", "#C50F1F", "#13A10E", "#C19C00",
                    "#0037DA", "#881798", "#3A96DD", "#CCCCCC",
                    "#767676", "#E74856", "#16C60C", "#F9F1A5",
                    "#3B78FF", "#B4009E", "#61D6D6", "#F2F2F2"
                ];
                for (var index = 0; index < ansiColors.Length; index++)
                {
                    var code = index < 8 ? 40 + index : 100 + index - 8;
                    await Paint(easy, $"\u001b[{code}m\u001b[2J\u001b[H");
                    var expected = ansiColors[index];
                    await Check(() => AssertPixel(host, expected, $"ANSI background {index}"));
                }
                await Paint(easy, "\u001b[48;5;196m\u001b[2J\u001b[H");
                await Check(() => AssertPixel(host, "#FF0000", "256-color background after theme"));
                await Paint(easy, "\u001b[48;2;18;52;86m\u001b[2J\u001b[H");
                await Check(() => AssertPixel(host, "#123456", "24-bit background after theme"));
                await Paint(easy, "\u001b[0m\u001b[2J\u001b[H");
                await Check(() => AssertPixel(host, "#17324A", "default background after SGR reset"));

                await Paint(easy, "\u001b[0m\u001b[2J\u001b[H" + string.Join("\r\n", Enumerable.Repeat(new string('M', 60), 15)));
                await Check(() => AssertTextColor(host, "#E8D492"));

                await Paint(easy, "\u001b]10;rgb:e8/d4/92\u001b\\\u001b]11;rgb:17/32/4a\u001b\\\u001b[0m\u001b[2J\u001b[H");
                await Check(() => AssertPixel(host, "#17324A", "default background after OSC 10/11"));
                await Paint(easy, "\u001b[0m\u001b[2J\u001b[H" + string.Join("\r\n", Enumerable.Repeat(new string('M', 60), 15)));
                await Check(() => AssertTextColor(host, "#E8D492"));
                await Paint(easy, "\u001b[41m\u001b[2J\u001b[H");
                await Check(() => AssertPixel(host, "#C50F1F", "ANSI red background after OSC 10/11"));
                easy.Theme = theme; // Save the corrected default color aliases.
                await Paint(easy, "\u001bc\u001b]104\u001b\\\u001b[0m\u001b[2J\u001b[H");
                await Check(() => AssertPixel(host, "#17324A", "default background after full reset"));
                await Paint(easy, "\u001b[41m\u001b[2J\u001b[H");
                await Check(() => AssertPixel(host, "#C50F1F", "ANSI red after full reset"));

                if (TerminalAppearanceFonts.IsInstalled("Courier New"))
                {
                    var text = "\u001b[?25l\u001b[0m\u001b[2J\u001b[H" +
                        string.Join("\r\n", Enumerable.Repeat("MMMM iii WWWW 0123456789", 8));
                    await Paint(easy, text);
                    var consolas = Capture(host);
                    easy.FontFamilyWhenSettingTheme = new System.Windows.Media.FontFamily("Courier New");
                    easy.Theme = theme;
                    await Paint(easy, text);
                    var courier = Capture(host);
                    await Check(() =>
                    {
                        var changed = consolas.Zip(courier, (left, right) => left != right).Count(different => different);
                        if (changed < 100) throw new Exception($"Changing family affected only {changed} sampled pixels.");
                        Console.WriteLine($"PASS: changing Consolas to Courier New changes {changed} rendered pixels.");
                        return Task.CompletedTask;
                    });
                    easy.FontFamilyWhenSettingTheme = new System.Windows.Media.FontFamily("Consolas");
                }
                else Console.WriteLine("SKIP: Courier New is not installed; font-family rendering was not compared.");

                easy.FontSizeWhenSettingTheme = 24;
                easy.Theme = theme;
                await Check(async () =>
                {
                    await WaitUntil(() => easy.Terminal.Rows < smallRows && easy.Terminal.Columns < smallColumns,
                        "larger font reducing terminal rows and columns");
                    Console.WriteLine($"PASS: font size changes grid from {smallColumns}x{smallRows} to {easy.Terminal.Columns}x{easy.Terminal.Rows}.");
                });
                await Check(async () =>
                {
                    var options = new ApplicationOptionsWindow { Owner = window };
                    try
                    {
                        options.Show();
                        if (options.OptionsTabs.Items.Count != 2 ||
                            options.OptionsTabs.Items[0] is not System.Windows.Controls.TabItem { Header: "System" } ||
                            options.OptionsTabs.Items[1] is not System.Windows.Controls.TabItem { Header: "Themes" } ||
                            options.OptionsTabs.SelectedIndex != 0)
                            throw new Exception("Application options did not open on the System tab with the expected sections.");
                        await WaitUntil(() => options.StartWithWindowsCheckBox.IsVisible &&
                            options.TerminalWorkingDirectoryTextBox.IsVisible, "System controls");
                        if (options.AppearancePreset.IsVisible) throw new Exception("Theme controls are visible on the System tab.");
                        options.TerminalWorkingDirectoryTextBox.Text = @"C:\Tab test";
                        options.OptionsTabs.SelectedIndex = 1;
                        await WaitUntil(() => options.AppearancePreset.IsVisible, "Themes controls");
                        if (options.StartWithWindowsCheckBox.IsVisible || options.TerminalWorkingDirectoryTextBox.IsVisible)
                            throw new Exception("System controls are visible on the Themes tab.");
                        if (options.ForegroundColor.IsReadOnly || options.BackgroundColor.IsReadOnly ||
                            options.ForegroundSwatch is not System.Windows.Controls.Button ||
                            options.BackgroundSwatch is not System.Windows.Controls.Button)
                            throw new Exception("Theme colors must be editable, with clickable color swatches.");
                        options.ForegroundSwatch.ApplyTemplate();
                        options.BackgroundSwatch.ApplyTemplate();
                        if (options.ForegroundSwatch.Template.FindName("SwatchSurface", options.ForegroundSwatch)
                                is not System.Windows.Controls.Border foregroundSurface ||
                            foregroundSurface.Background is not SolidColorBrush foregroundBrush ||
                            foregroundBrush.Color != (Color)ColorConverter.ConvertFromString(options.ForegroundColor.Text)! ||
                            options.BackgroundSwatch.Template.FindName("SwatchSurface", options.BackgroundSwatch)
                                is not System.Windows.Controls.Border backgroundSurface ||
                            backgroundSurface.Background is not SolidColorBrush backgroundBrush ||
                            backgroundBrush.Color != (Color)ColorConverter.ConvertFromString(options.BackgroundColor.Text)!)
                            throw new Exception("Color swatches do not display the selected foreground and background colors.");
                        var fonts = options.AppearanceFont.Items.OfType<string>().Take(2).ToArray();
                        if (fonts.Length == 0) throw new Exception("No installed fonts were available to test the selector.");
                        foreach (var font in fonts)
                        {
                            if (options.AppearanceFont.ItemTemplate.LoadContent() is not System.Windows.Controls.Grid preview ||
                                preview.Children.Count != 2 ||
                                preview.Children[0] is not System.Windows.Controls.TextBlock name ||
                                preview.Children[1] is not System.Windows.Controls.TextBlock sample)
                                throw new Exception("Font selector does not provide both a name and a sample.");
                            preview.DataContext = font;
                            await options.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
                            if (name.Text != font || sample.Text != "Dockerino-Lamborgino123!" ||
                                !string.Equals(sample.FontFamily.Source, font, StringComparison.OrdinalIgnoreCase))
                                throw new Exception($"Font selector preview mismatch for {font}: name='{name.Text}', sample='{sample.Text}', family='{sample.FontFamily.Source}'.");
                        }
                        var selectedFont = fonts[0];
                        options.AppearanceFont.SelectedItem = selectedFont;
                        if (!Equals(options.AppearanceFont.SelectedItem, selectedFont))
                            throw new Exception("Font selector no longer retains the selected font family.");
                        options.AppearancePreset.SelectedIndex = 2;
                        if (options.ForegroundColor.Text != "#FFFFFF" || options.BackgroundColor.Text != "#000000")
                            throw new Exception("Selecting Alto contraste did not restore its colors.");
                        options.AppearanceSize.SelectedItem = 17;
                        if ((options.AppearancePreset.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Tag as string != "custom")
                            throw new Exception("Editing the font size did not select Personalizado.");
                        options.OptionsTabs.SelectedIndex = 0;
                        await WaitUntil(() => options.TerminalWorkingDirectoryTextBox.IsVisible, "System controls after switching back");
                        if (options.TerminalWorkingDirectoryTextBox.Text != @"C:\Tab test" ||
                            !Equals(options.AppearanceSize.SelectedItem, 17))
                            throw new Exception("Switching tabs lost unsaved option edits.");
                        Console.WriteLine("PASS: font selector shows the name and a sample in each tested font; options tabs retain edits.");
                    }
                    finally { options.Close(); }
                });
                Console.WriteLine($"Completed with {failures.Count} failed check(s).");
                result = failures.Count == 0 ? 0 : 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"FAIL: {exception}");
            }
            finally
            {
                session.Stop();
                // The native renderer must remain alive while the stopped
                // ConPTY worker finishes publishing its final output.
                await Task.Delay(1500);
                window.Close();
            }
        };
        application.Run(window);
        return result;
    }

    private static uint ToValue(string value) =>
        EasyTerminalControl.ColorToVal((Color)ColorConverter.ConvertFromString(value)!);

    private static async Task Paint(EasyTerminalControl terminal, string sequence)
    {
        terminal.ConPTYTerm.WriteToUITerminal(sequence);
        await Task.Delay(500);
    }

    private static async Task AssertPixel(HwndHost host, string expected, string description)
    {
        var color = (Color)ColorConverter.ConvertFromString(expected)!;
        var point = host.PointToScreen(new System.Windows.Point(host.ActualWidth * 0.75, host.ActualHeight * 0.75));
        var deadline = Stopwatch.StartNew();
        System.Drawing.Color actual = default;
        while (deadline.Elapsed < TimeSpan.FromSeconds(5))
        {
            using var bitmap = new Bitmap(1, 1);
            using var graphics = Graphics.FromImage(bitmap);
            graphics.CopyFromScreen((int)point.X, (int)point.Y, 0, 0, new System.Drawing.Size(1, 1));
            actual = bitmap.GetPixel(0, 0);
            if (actual.R == color.R && actual.G == color.G && actual.B == color.B)
            {
                Console.WriteLine($"PASS: {description} = {expected}.");
                return;
            }
            await Task.Delay(100);
        }
        throw new Exception($"{description}: expected {expected}, sampled #{actual.R:X2}{actual.G:X2}{actual.B:X2}. Ensure the test window is visible and unobscured.");
    }

    private static Task AssertTextColor(HwndHost host, string expected)
    {
        var color = (Color)ColorConverter.ConvertFromString(expected)!;
        var origin = host.PointToScreen(new System.Windows.Point(0, 0));
        var bottomRight = host.PointToScreen(new System.Windows.Point(host.ActualWidth, host.ActualHeight));
        var width = (int)(bottomRight.X - origin.X);
        var height = (int)(bottomRight.Y - origin.Y);
        using var bitmap = new Bitmap(width, height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen((int)origin.X, (int)origin.Y, 0, 0, new System.Drawing.Size(width, height));
        var counts = new Dictionary<int, int>();
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var actual = bitmap.GetPixel(x, y);
            var rgb = actual.ToArgb() & 0xFFFFFF;
            counts[rgb] = counts.GetValueOrDefault(rgb) + 1;
            // ClearType blends channels independently, so a glyph need not
            // contain any pixel equal to its nominal foreground color.
            if (actual.R >= color.R - 5 && actual.G >= 150 && actual.B >= 100 &&
                actual.R > actual.G && actual.G > actual.B)
            {
                Console.WriteLine($"PASS: rendered text contains ClearType pixels compatible with foreground {expected}.");
                return Task.CompletedTask;
            }
        }
        var common = string.Join(", ", counts.OrderByDescending(pair => pair.Value).Take(8).Select(pair => $"#{pair.Key:X6}:{pair.Value}"));
        throw new Exception($"Rendered text did not contain a compatible ClearType foreground for {expected}; common pixels: {common}.");
    }

    private static int[] Capture(HwndHost host)
    {
        var origin = host.PointToScreen(new System.Windows.Point(0, 0));
        var end = host.PointToScreen(new System.Windows.Point(host.ActualWidth, host.ActualHeight));
        var width = (int)(end.X - origin.X);
        var height = (int)(end.Y - origin.Y);
        using var bitmap = new Bitmap(width, height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen((int)origin.X, (int)origin.Y, 0, 0, new System.Drawing.Size(width, height));
        var pixels = new int[width * height];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            pixels[y * width + x] = bitmap.GetPixel(x, y).ToArgb();
        return pixels;
    }

    private static async Task WaitUntil(Func<bool> condition, string description)
    {
        var deadline = Stopwatch.StartNew();
        while (!condition())
        {
            if (deadline.Elapsed > TimeSpan.FromSeconds(20)) throw new TimeoutException($"Timed out waiting for {description}.");
            await Task.Delay(100);
        }
    }

    private static HwndHost? FindHost(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is HwndHost host) return host;
            if (FindHost(child) is { } nested) return nested;
        }
        return null;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
}
