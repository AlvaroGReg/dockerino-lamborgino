using System.Windows.Media;

namespace DockerinoLamborgino.App;

internal static class TerminalAppearanceFonts
{
    public static IReadOnlyList<string> Installed() => Fonts.SystemFontFamilies
        .Select(font => font.Source)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
        .ToArray();

    public static bool IsInstalled(string name) =>
        Installed().Contains(name, StringComparer.OrdinalIgnoreCase);
}
