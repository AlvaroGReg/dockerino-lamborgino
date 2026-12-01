using DockerinoLamborgino.App;
using Xunit;

namespace DockerinoLamborgino.Core.Tests;

public sealed class ApplicationOptionsStoreTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "dockerino-options-" + Guid.NewGuid().ToString("N"));
    private readonly string filePath;

    public ApplicationOptionsStoreTests()
    {
        Directory.CreateDirectory(directory);
        filePath = Path.Combine(directory, "application-options.json");
    }

    [Fact]
    public void Missing_options_use_the_C_drive_root()
    {
        var store = new ApplicationOptionsStore(filePath);

        Assert.Equal(@"C:\", store.GetTerminalWorkingDirectory());
    }

    [Fact]
    public void Saved_working_directory_is_normalized_and_persisted()
    {
        var selectedDirectory = Path.Combine(directory, "terminal");
        Directory.CreateDirectory(selectedDirectory);
        var store = new ApplicationOptionsStore(filePath);

        store.SaveTerminalWorkingDirectory(selectedDirectory);

        Assert.Equal(Path.GetFullPath(selectedDirectory), new ApplicationOptionsStore(filePath).GetTerminalWorkingDirectory());
        Assert.Equal(Path.GetFullPath(selectedDirectory), store.GetAvailableTerminalWorkingDirectory());
    }

    [Fact]
    public void Unavailable_saved_directory_has_actionable_diagnostic()
    {
        var missingDirectory = Path.Combine(directory, "removed");
        var store = new ApplicationOptionsStore(filePath);
        store.SaveTerminalWorkingDirectory(missingDirectory);

        var error = Assert.Throws<DirectoryNotFoundException>(store.GetAvailableTerminalWorkingDirectory);

        Assert.Contains(missingDirectory, error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Application options", error.Message);
    }

    [Fact]
    public void Relative_working_directory_is_rejected()
    {
        var store = new ApplicationOptionsStore(filePath);

        Assert.Throws<ArgumentException>(() => store.SaveTerminalWorkingDirectory("relative-folder"));
    }

    public void Dispose()
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
    }
}
