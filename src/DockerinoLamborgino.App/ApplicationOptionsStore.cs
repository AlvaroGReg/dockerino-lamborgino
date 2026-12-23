using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DockerinoLamborgino.App;

internal sealed class ApplicationOptionsStore
{
    public const string DefaultTerminalWorkingDirectory = @"C:\";

    private readonly string filePath;

    public ApplicationOptionsStore(string? filePath = null)
    {
        this.filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DockerinoLamborgino",
            "application-options.json");
    }

    public string GetTerminalWorkingDirectory()
    {
        if (!File.Exists(filePath)) return DefaultTerminalWorkingDirectory;

        var options = ReadOptions();
        return NormalizeWorkingDirectory(options["TerminalWorkingDirectory"]?.GetValue<string>()
            ?? throw new InvalidDataException("The terminal working directory is missing."));
    }

    public string GetAvailableTerminalWorkingDirectory()
    {
        var directory = GetTerminalWorkingDirectory();
        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException(
                $"The new-terminal working directory is unavailable: '{directory}'. " +
                "Choose an existing folder in Application options.");
        return directory;
    }

    public void SaveTerminalWorkingDirectory(string directory)
    {
        var options = ReadOptions();
        options["TerminalWorkingDirectory"] = NormalizeWorkingDirectory(directory);
        WriteOptions(options);
    }

    public TerminalAppearanceResult GetTerminalAppearance(Func<string, bool> fontAvailable)
    {
        var warnings = new List<string>();
        var options = ReadOptions();
        var hasAppearance = options.TryGetPropertyValue("TerminalAppearance", out var node);
        if (hasAppearance && node is not JsonObject)
            warnings.Add("Invalid terminal appearance; using Oscuro suave.");
        var appearance = node as JsonObject;

        string? ReadString(string name) =>
            appearance?[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
        var preset = appearance is null ? "soft-dark" : ReadString("Preset");
        var selected = preset is null ? null : TerminalAppearance.PresetById(preset);
        if (selected is null && preset != "custom")
        {
            warnings.Add("Invalid terminal appearance preset; using Oscuro suave.");
            preset = "soft-dark";
            selected = TerminalAppearance.SoftDark;
        }

        var fallback = TerminalAppearance.SoftDark;
        var font = selected?.FontFamily ?? ReadString("FontFamily");
        var size = selected?.FontSize ?? (appearance?["FontSize"] is JsonValue sizeValue &&
            sizeValue.TryGetValue<int>(out var number) ? number : 0);
        var foreground = selected?.Foreground ?? ReadString("Foreground");
        var background = selected?.Background ?? ReadString("Background");
        if (string.IsNullOrWhiteSpace(font) || !fontAvailable(font))
        {
            warnings.Add($"Terminal font '{font}' is unavailable; using {fallback.FontFamily}.");
            font = fallback.FontFamily;
            if (!fontAvailable(font))
            {
                var alternate = new[] { "Lucida Console", "Courier New" }.FirstOrDefault(fontAvailable);
                warnings.Add(alternate is null
                    ? $"The fallback font {font} is also unavailable; the renderer will substitute a font."
                    : $"The fallback font {font} is unavailable; using {alternate}.");
                if (alternate is not null) font = alternate;
            }
        }
        if (size is < 10 or > 28) { warnings.Add("Invalid terminal font size; using Oscuro suave."); size = fallback.FontSize; }
        if (!TerminalAppearance.IsColor(foreground)) { warnings.Add("Invalid terminal foreground; using Oscuro suave."); foreground = fallback.Foreground; }
        if (!TerminalAppearance.IsColor(background)) { warnings.Add("Invalid terminal background; using Oscuro suave."); background = fallback.Background; }
        return new(new TerminalAppearance(preset!, font, size, foreground!.ToUpperInvariant(), background!.ToUpperInvariant()), warnings);
    }

    public void SaveOptions(string directory, TerminalAppearance appearance)
    {
        ArgumentNullException.ThrowIfNull(appearance);
        if (appearance.FontSize is < 10 or > 28 || string.IsNullOrWhiteSpace(appearance.FontFamily) ||
            !TerminalAppearance.IsColor(appearance.Foreground) || !TerminalAppearance.IsColor(appearance.Background) ||
            (appearance.Preset != "custom" && TerminalAppearance.PresetById(appearance.Preset) is null))
            throw new ArgumentException("Invalid terminal appearance.", nameof(appearance));
        var options = ReadOptions();
        options["TerminalWorkingDirectory"] = NormalizeWorkingDirectory(directory);
        options["TerminalAppearance"] = JsonSerializer.SerializeToNode(appearance);
        WriteOptions(options);
    }

    private JsonObject ReadOptions()
    {
        if (!File.Exists(filePath)) return new JsonObject();
        return JsonNode.Parse(File.ReadAllText(filePath)) as JsonObject
            ?? throw new InvalidDataException("Application options are empty or invalid.");
    }

    private void WriteOptions(JsonObject options)
    {
        var parent = Path.GetDirectoryName(filePath)
            ?? throw new InvalidOperationException("The application-options file has no parent directory.");
        Directory.CreateDirectory(parent);

        var temporary = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, options.ToJsonString());
            File.Move(temporary, filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    public static string NormalizeWorkingDirectory(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        var trimmed = directory.Trim();
        if (!Path.IsPathFullyQualified(trimmed))
            throw new ArgumentException("Enter an absolute working-directory path.", nameof(directory));
        return Path.GetFullPath(trimmed);
    }

}
