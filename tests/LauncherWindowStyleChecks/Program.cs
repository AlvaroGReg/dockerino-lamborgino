using System.Runtime.InteropServices;
using System.Windows.Interop;
using DockerinoLamborgino.App;

internal static class Program
{
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [STAThread]
    private static void Main()
    {
        var launcher = new LauncherWindow();
        try
        {
            var handle = new WindowInteropHelper(launcher).EnsureHandle();
            var style = GetWindowLong(handle, -20);
            if ((style & 0x80) == 0 || (style & 0x40000) != 0)
                throw new Exception($"Launcher extended style does not exclude it from Alt+Tab: 0x{style:X8}.");
            Console.WriteLine("Launcher window style check passed.");
        }
        finally
        {
            launcher.Close();
        }
    }
}
