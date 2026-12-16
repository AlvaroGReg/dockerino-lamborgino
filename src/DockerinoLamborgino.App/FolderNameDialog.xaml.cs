using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace DockerinoLamborgino.App;

public partial class FolderNameDialog : Window
{
    private FolderNameDialog(Window owner, string title, string initialName)
    {
        InitializeComponent();
        Owner = owner;
        Title = title;
        TitleText.Text = title;
        NameBox.Text = initialName;
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    public static string? Show(Window owner, string title, string initialName = "")
    {
        var dialog = new FolderNameDialog(owner, title, initialName);
        return dialog.ShowDialog() == true ? dialog.NameBox.Text.Trim() : null;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            ErrorText.Visibility = Visibility.Visible;
            UIElementAutomationPeer.FromElement(ErrorText)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            NameBox.Focus();
            return;
        }

        DialogResult = true;
    }

    private void NameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (ErrorText is not null)
            ErrorText.Visibility = Visibility.Collapsed;
    }
}
