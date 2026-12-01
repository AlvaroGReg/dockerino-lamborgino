using System.IO;
using System.Text.Json;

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

        var options = JsonSerializer.Deserialize<StoredOptions>(File.ReadAllText(filePath))
            ?? throw new InvalidDataException("Application options are empty or invalid.");
        return NormalizeWorkingDirectory(options.TerminalWorkingDirectory);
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
        var normalized = NormalizeWorkingDirectory(directory);
        var parent = Path.GetDirectoryName(filePath)
            ?? throw new InvalidOperationException("The application-options file has no parent directory.");
        Directory.CreateDirectory(parent);

        var temporary = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(new StoredOptions(normalized)));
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

    private sealed record StoredOptions(string TerminalWorkingDirectory);
}
