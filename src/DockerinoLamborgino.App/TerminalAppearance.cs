namespace DockerinoLamborgino.App;

internal sealed record TerminalAppearance(string Preset, string FontFamily, int FontSize, string Foreground, string Background)
{
    public static readonly TerminalAppearance Default = new("default", "Consolas", 14, "#CCCCCC", "#0C0C0C");
    public static readonly TerminalAppearance LargeText = new("large", "Consolas", 18, "#CCCCCC", "#0C0C0C");
    public static readonly TerminalAppearance HighContrast = new("contrast", "Consolas", 14, "#FFFFFF", "#000000");
    public static readonly TerminalAppearance SoftDark = new("soft-dark", "Consolas", 14, "#D9E8E6", "#101A1D");

    public static TerminalAppearance? PresetById(string id) => id switch
    {
        "default" => Default,
        "large" => LargeText,
        "contrast" => HighContrast,
        "soft-dark" => SoftDark,
        _ => null
    };

    public static bool IsColor(string? value) =>
        value is { Length: 7 } && value[0] == '#' &&
        value.AsSpan(1).IndexOfAnyExcept("0123456789abcdefABCDEF") < 0;
}

internal sealed record TerminalAppearanceResult(TerminalAppearance Appearance, IReadOnlyList<string> Warnings);
