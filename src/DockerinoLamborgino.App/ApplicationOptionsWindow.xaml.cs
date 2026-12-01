using System.IO;
using System.Windows;

namespace DockerinoLamborgino.App;

public partial class ApplicationOptionsWindow : Window
{
    private readonly WindowsStartupSetting startupSetting = new();
    private readonly ApplicationOptionsStore applicationOptions = new();

    public ApplicationOptionsWindow()
    {
        InitializeComponent();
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
            applicationOptions.SaveTerminalWorkingDirectory(TerminalWorkingDirectoryTextBox.Text);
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
}
