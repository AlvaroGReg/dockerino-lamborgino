using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace DockerinoLamborgino.App;

public partial class ApplicationOptionsWindow : Window
{
    private readonly WindowsStartupSetting startupSetting = new();
    private readonly ApplicationOptionsStore applicationOptions = new();
    private bool updatingAppearance;

    public ApplicationOptionsWindow()
    {
        InitializeComponent();
        updatingAppearance = true;
        AppearanceFont.ItemsSource = TerminalAppearanceFonts.Installed();
        AppearanceSize.ItemsSource = Enumerable.Range(10, 19).ToArray();
        try
        {
            var appearance = applicationOptions.GetTerminalAppearance(TerminalAppearanceFonts.IsInstalled);
            SetAppearance(appearance.Appearance);
            if (appearance.Warnings.Count > 0) StatusText.Text = string.Join(" ", appearance.Warnings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException)
        {
            SetAppearance(TerminalAppearance.SoftDark);
            StatusText.Text = $"Could not read terminal appearance: {ex.Message}";
        }
        updatingAppearance = false;
        try
        {
            TerminalWorkingDirectoryTextBox.Text = applicationOptions.GetTerminalWorkingDirectory();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or
                                   InvalidOperationException or System.IO.IOException or
                                   System.Text.Json.JsonException or ArgumentException or NotSupportedException)
        {
            TerminalWorkingDirectoryTextBox.Text = ApplicationOptionsStore.DefaultTerminalWorkingDirectory;
            StatusText.Text = $"Could not read the new-terminal working directory: {ex.Message}";
        }
        try
        {
            StartWithWindowsCheckBox.IsChecked = startupSetting.IsEnabled();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or
                                   InvalidOperationException or System.IO.IOException)
        {
            StatusText.Text = $"Could not read the Windows startup setting: {ex.Message}";
            StartWithWindowsCheckBox.IsEnabled = false;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (AppearanceFont.SelectedItem is not string font || AppearanceSize.SelectedItem is not int size ||
                !TerminalAppearance.IsColor(ForegroundColor.Text) || !TerminalAppearance.IsColor(BackgroundColor.Text))
                throw new ArgumentException("Choose an installed font, size, and foreground/background colors.");
            var preset = (AppearancePreset.SelectedItem as ComboBoxItem)?.Tag as string ?? "custom";
            var appearance = new TerminalAppearance(preset, font, size,
                ForegroundColor.Text.ToUpperInvariant(), BackgroundColor.Text.ToUpperInvariant());
            applicationOptions.SaveOptions(TerminalWorkingDirectoryTextBox.Text, appearance);
            startupSetting.SetEnabled(StartWithWindowsCheckBox.IsChecked == true);
            DialogResult = true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or
                                   InvalidOperationException or System.IO.IOException or ArgumentException or
                                   System.Text.Json.JsonException or NotSupportedException)
        {
            StatusText.Text = $"Could not save application options: {ex.Message}";
        }
    }

    private void BrowseTerminalDirectory_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Select the working directory for new terminals"
        };
        var current = TerminalWorkingDirectoryTextBox.Text;
        if (Directory.Exists(current)) dialog.InitialDirectory = current;
        if (dialog.ShowDialog(this) == true)
            TerminalWorkingDirectoryTextBox.Text = dialog.FolderName;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void SetAppearance(TerminalAppearance appearance)
    {
        AppearancePreset.SelectedItem = AppearancePreset.Items.OfType<ComboBoxItem>()
            .First(item => (string)item.Tag == appearance.Preset);
        AppearanceFont.SelectedItem = AppearanceFont.Items.OfType<string>()
            .FirstOrDefault(name => string.Equals(name, appearance.FontFamily, StringComparison.OrdinalIgnoreCase));
        AppearanceSize.SelectedItem = appearance.FontSize;
        ForegroundColor.Text = appearance.Foreground;
        BackgroundColor.Text = appearance.Background;
        UpdateSwatches();
    }

    private void AppearancePreset_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (updatingAppearance || !IsInitialized) return;
        var id = (AppearancePreset.SelectedItem as ComboBoxItem)?.Tag as string;
        if (id is null || TerminalAppearance.PresetById(id) is not { } preset) return;
        updatingAppearance = true;
        SetAppearance(preset);
        updatingAppearance = false;
    }

    private void AppearanceField_Changed(object sender, SelectionChangedEventArgs e) => MarkCustom();

    private void AppearanceColor_Changed(object sender, TextChangedEventArgs e)
    {
        if (!IsInitialized) return;
        UpdateSwatches();
        MarkCustom();
    }

    private void ChooseForegroundColor_Click(object sender, RoutedEventArgs e) =>
        ChooseColor(ForegroundColor);

    private void ChooseBackgroundColor_Click(object sender, RoutedEventArgs e) =>
        ChooseColor(BackgroundColor);

    private void ChooseColor(TextBox target)
    {
        var fallbackValue = ReferenceEquals(target, ForegroundColor)
            ? TerminalAppearance.SoftDark.Foreground
            : TerminalAppearance.SoftDark.Background;
        var initial = TerminalAppearance.IsColor(target.Text)
            ? (Color)ColorConverter.ConvertFromString(target.Text)!
            : (Color)ColorConverter.ConvertFromString(fallbackValue)!;
        var customColors = Marshal.AllocHGlobal(sizeof(uint) * 16);
        try
        {
            for (var index = 0; index < 16; index++)
                Marshal.WriteInt32(customColors, index * sizeof(uint), 0);

            var dialog = new ChooseColorDialog
            {
                Size = (uint)Marshal.SizeOf<ChooseColorDialog>(),
                Owner = new WindowInteropHelper(this).Handle,
                Color = (uint)(initial.R | (initial.G << 8) | (initial.B << 16)),
                CustomColors = customColors,
                Flags = 0x00000003
            };
            if (!ChooseColor(ref dialog)) return;

            target.Text = $"#{dialog.Color & 0xFF:X2}{(dialog.Color >> 8) & 0xFF:X2}{(dialog.Color >> 16) & 0xFF:X2}";
        }
        finally
        {
            Marshal.FreeHGlobal(customColors);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ChooseColorDialog
    {
        public uint Size;
        public IntPtr Owner;
        public IntPtr Instance;
        public uint Color;
        public IntPtr CustomColors;
        public uint Flags;
        public IntPtr CustomData;
        public IntPtr Hook;
        public IntPtr TemplateName;
    }

    [DllImport("comdlg32.dll", EntryPoint = "ChooseColorW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ChooseColor(ref ChooseColorDialog dialog);

    private void MarkCustom()
    {
        if (updatingAppearance || !IsInitialized) return;
        AppearancePreset.SelectedItem = AppearancePreset.Items.OfType<ComboBoxItem>()
            .First(item => (string)item.Tag == "custom");
    }

    private void UpdateSwatches()
    {
        if (ForegroundSwatch is null || BackgroundSwatch is null) return;
        ForegroundSwatch.Background = TerminalAppearance.IsColor(ForegroundColor.Text)
            ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(ForegroundColor.Text)!) : Brushes.Transparent;
        BackgroundSwatch.Background = TerminalAppearance.IsColor(BackgroundColor.Text)
            ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(BackgroundColor.Text)!) : Brushes.Transparent;
    }
}
