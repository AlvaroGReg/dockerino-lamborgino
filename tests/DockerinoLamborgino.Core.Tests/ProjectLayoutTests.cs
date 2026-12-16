using DockerinoLamborgino.Core;
using Xunit;

namespace DockerinoLamborgino.Core.Tests;

public sealed class ProjectLayoutTests
{
    [Fact]
    public void MigrationPreservesOldOrderAndUnavailableProjects()
    {
        var directory = NewDirectory();
        try
        {
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            var c = Guid.NewGuid();
            new DisplayOrderStore(directory).Save([b, a]);
            var store = new ProjectLayoutStore(directory);
            var layout = store.Read([a, c]);
            Assert.Equal(new[] { b, a, c }, layout.Entries.Cast<ProjectLayoutProject>().Select(p => p.ProjectId));
            store.Save(layout);
            Assert.Equal(new[] { b, a, c }, store.Read([a]).Entries.Cast<ProjectLayoutProject>().Select(p => p.ProjectId));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public void FolderOperationsAndPersistencePreserveMembershipAndOrder()
    {
        var directory = NewDirectory();
        try
        {
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            var c = Guid.NewGuid();
            var store = new ProjectLayoutStore(directory);
            var layout = store.Read([a, b, c]);
            var folderId = layout.CreateFolder(" First ", 1);
            layout.RenameFolder(folderId, "Renamed");
            layout.SetExpanded(folderId, true);
            layout.MoveProject(a, folderId, 0);
            layout.MoveProject(c, folderId, 1);
            layout.MoveProject(c, folderId, 0);
            store.Save(layout);
            layout = store.Read([a, b, c]);
            var folder = Assert.IsType<ProjectLayoutFolder>(layout.Entries[0]);
            Assert.Equal("Renamed", folder.Name);
            Assert.True(folder.IsExpanded);
            Assert.Equal(new[] { c, a }, folder.Projects);
            layout.MoveProject(c, null, 2);
            layout.DeleteFolder(folderId);
            Assert.Equal(new[] { a, b, c }, layout.Entries.Cast<ProjectLayoutProject>().Select(p => p.ProjectId));
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public void MovesBetweenFoldersAndReordersTopLevel()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var layout = new ProjectLayout([new ProjectLayoutProject(a), new ProjectLayoutProject(b)]);
        var first = layout.CreateFolder("first", 0);
        var second = layout.CreateFolder("second", 1);
        layout.MoveProject(a, first, 0);
        layout.MoveProject(a, second, 0);
        Assert.Empty(((ProjectLayoutFolder)layout.Entries[0]).Projects);
        Assert.Equal(new[] { a }, ((ProjectLayoutFolder)layout.Entries[1]).Projects);
        Assert.True(layout.MoveTopLevel(layout.Entries[2], 0));
        Assert.Equal(b, ((ProjectLayoutProject)layout.Entries[0]).ProjectId);
        Assert.False(layout.MoveProject(b, null, 1));
    }

    [Fact]
    public void InvalidLayoutsAndMovesAreRejectedWithoutLosingProjects()
    {
        var a = Guid.NewGuid();
        var folder = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => new ProjectLayout([
            new ProjectLayoutProject(a), new ProjectLayoutFolder(folder, "folder", false, [a])]));
        var layout = new ProjectLayout([new ProjectLayoutProject(a)]);
        Assert.Throws<ArgumentException>(() => layout.MoveProject(a, folder, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.MoveProject(a, null, 2));
        Assert.Equal(a, ((ProjectLayoutProject)Assert.Single(layout.Entries)).ProjectId);
    }

    private static string NewDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dockerino-layout-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
