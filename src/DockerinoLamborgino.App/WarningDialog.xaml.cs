using System.Windows;
using System.Windows.Input;

namespace DockerinoLamborgino.App;

public partial class WarningDialog : Window
{
    private MessageBoxResult result;

    private WarningDialog(Window owner, string message, string title, bool allowCancel)
    {
        InitializeComponent();
        Owner = owner;
        Title = title;
        TitleText.Text = title;
        MessageText.Text = message;
        result = allowCancel ? MessageBoxResult.Cancel : MessageBoxResult.No;
        CancelButton.Visibility = allowCancel ? Visibility.Visible : Visibility.Collapsed;
        Loaded += (_, _) => (allowCancel ? CancelButton : NoButton).Focus();
    }

    public static MessageBoxResult Show(Window owner, string message, string title, bool allowCancel = false)
    {
        var dialog = new WarningDialog(owner, message, title, allowCancel);
        dialog.ShowDialog();
        return dialog.result;
    }

    private void Yes_Click(object sender, RoutedEventArgs e) { result = MessageBoxResult.Yes; Close(); }
    private void No_Click(object sender, RoutedEventArgs e) { result = MessageBoxResult.No; Close(); }
    private void Cancel_Click(object sender, RoutedEventArgs e) { Close(); }
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        Close();
    }
}
