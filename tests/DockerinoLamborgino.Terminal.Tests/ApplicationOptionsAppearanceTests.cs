using DockerinoLamborgino.App;
using System.IO;
using Xunit;

namespace DockerinoLamborgino.Terminal.Tests;

public sealed class ApplicationOptionsAppearanceTests
{
    [Fact]
    public void LegacyOptionsUseSoftDarkAndPreserveDirectoryOnSave()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dockerino-options-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """{"TerminalWorkingDirectory":"C:\\"}""");
            var store = new ApplicationOptionsStore(path);
            Assert.Equal(TerminalAppearance.SoftDark, store.GetTerminalAppearance(_ => true).Appearance);
            store.SaveOptions(@"C:\", TerminalAppearance.LargeText);
            Assert.Equal(@"C:\", store.GetTerminalWorkingDirectory());
            Assert.Equal(TerminalAppearance.LargeText, store.GetTerminalAppearance(_ => true).Appearance);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void InvalidAppearanceFieldsDoNotDiscardValidFieldsOrDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dockerino-options-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """
                {"TerminalWorkingDirectory":"C:\\","TerminalAppearance":{"Preset":"custom","FontFamily":"Consolas","FontSize":"invalid","Foreground":"#123456","Background":"bad"}}
                """);
            var store = new ApplicationOptionsStore(path);
            var result = store.GetTerminalAppearance(_ => true);
            Assert.Equal(@"C:\", store.GetTerminalWorkingDirectory());
            Assert.Equal("Consolas", result.Appearance.FontFamily);
            Assert.Equal(TerminalAppearance.SoftDark.FontSize, result.Appearance.FontSize);
            Assert.Equal("#123456", result.Appearance.Foreground);
            Assert.Equal(TerminalAppearance.SoftDark.Background, result.Appearance.Background);
            Assert.NotEmpty(result.Warnings);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void MissingFontFallsBackWithoutLosingOtherCustomValues()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dockerino-options-{Guid.NewGuid():N}.json");
        try
        {
            var store = new ApplicationOptionsStore(path);
            var custom = new TerminalAppearance("custom", "Unavailable", 20, "#123456", "#654321");
            store.SaveOptions(@"C:\", custom);
            var result = store.GetTerminalAppearance(name => name != "Unavailable");
            Assert.Equal(TerminalAppearance.SoftDark.FontFamily, result.Appearance.FontFamily);
            Assert.Equal(20, result.Appearance.FontSize);
            Assert.Equal("#123456", result.Appearance.Foreground);
            Assert.NotEmpty(result.Warnings);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(9)]
    [InlineData(29)]
    public void SaveRejectsFontSizesOutsideRequiredRange(int size)
    {
        var path = Path.Combine(Path.GetTempPath(), $"dockerino-options-{Guid.NewGuid():N}.json");
        var store = new ApplicationOptionsStore(path);
        Assert.Throws<ArgumentException>(() => store.SaveOptions(@"C:\",
            new TerminalAppearance("custom", "Consolas", size, "#112233", "#334455")));
        Assert.False(File.Exists(path));
    }

    [Theory]
    [InlineData("#12345")]
    [InlineData("#12345Z")]
    [InlineData("#FF123456")]
    public void SaveRejectsInvalidColors(string color)
    {
        var store = new ApplicationOptionsStore(Path.Combine(Path.GetTempPath(), $"dockerino-options-{Guid.NewGuid():N}.json"));
        Assert.Throws<ArgumentException>(() => store.SaveOptions(@"C:\",
            new TerminalAppearance("custom", "Consolas", 14, color, "#334455")));
    }

    [Fact]
    public void SavingDirectoryPreservesAppearanceAndUnrelatedFields()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dockerino-options-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """{"TerminalWorkingDirectory":"C:\\","Other":{"Value":3},"TerminalAppearance":{"Preset":"large"}}""");
            var store = new ApplicationOptionsStore(path);
            store.SaveTerminalWorkingDirectory(@"C:\");
            Assert.Equal(TerminalAppearance.LargeText, store.GetTerminalAppearance(_ => true).Appearance);
            using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
            Assert.Equal(3, json.RootElement.GetProperty("Other").GetProperty("Value").GetInt32());
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData("default")]
    [InlineData("large")]
    [InlineData("contrast")]
    [InlineData("soft-dark")]
    public void PresetsRoundTrip(string id)
    {
        var path = Path.Combine(Path.GetTempPath(), $"dockerino-options-{Guid.NewGuid():N}.json");
        try
        {
            var preset = TerminalAppearance.PresetById(id)!;
            var store = new ApplicationOptionsStore(path);
            store.SaveOptions(@"C:\", preset);
            Assert.Equal(preset, new ApplicationOptionsStore(path).GetTerminalAppearance(_ => true).Appearance);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void InvalidPresetWarnsAndUsesSoftDarkWithoutChangingDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dockerino-options-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """{"TerminalWorkingDirectory":"C:\\","TerminalAppearance":{"Preset":"unknown"}}""");
            var store = new ApplicationOptionsStore(path);
            var result = store.GetTerminalAppearance(_ => true);
            Assert.Equal(TerminalAppearance.SoftDark, result.Appearance);
            Assert.NotEmpty(result.Warnings);
            Assert.Equal(@"C:\", store.GetTerminalWorkingDirectory());
        }
        finally { File.Delete(path); }
    }
}
