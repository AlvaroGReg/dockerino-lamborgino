using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DockerinoLamborgino.Core;

/// <summary>Persists visual project organization separately from project configuration.</summary>
public sealed class ProjectLayoutStore(string directory)
{
    private string LayoutPath => Path.Combine(directory, ".projects.layout");

    /// <summary>Reads the layout, or imports the existing project order on first use.</summary>
    public ProjectLayout Read(IEnumerable<Guid> projectIds)
    {
        ArgumentNullException.ThrowIfNull(projectIds);
        ProjectLayout layout;
        if (File.Exists(LayoutPath))
        {
            var data = JsonSerializer.Deserialize<List<EntryData>>(File.ReadAllText(LayoutPath))
                ?? throw new InvalidDataException("The saved project layout is invalid.");
            try
            {
                layout = new ProjectLayout(data.Select(e => e switch
                {
                    { Kind: "project", Projects: null } => (ProjectLayoutEntry)new ProjectLayoutProject(e.Id),
                    { Kind: "folder", Projects: not null, Name: not null } =>
                        new ProjectLayoutFolder(e.Id, e.Name, e.Expanded, e.Projects),
                    _ => throw new InvalidDataException("The saved project layout is invalid.")
                }));
            }
            catch (ArgumentException ex) { throw new InvalidDataException("The saved project layout is invalid.", ex); }
        }
        else
        {
            var order = new DisplayOrderStore(directory).Read();
            layout = new ProjectLayout(order.Where(id => id != Guid.Empty).Distinct()
                .Select(id => new ProjectLayoutProject(id)));
        }
        layout.IncludeProjects(projectIds);
        return layout;
    }

    public void Save(ProjectLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        Directory.CreateDirectory(directory);
        var path = LayoutPath;
        var name = "DockerinoLamborgino-Layout-" + Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant())));
        using var mutex = new Mutex(false, name);
        var acquired = false;
        var temporary = Path.Combine(directory, $".{Guid.NewGuid():N}.tmp");
        try
        {
            try { acquired = mutex.WaitOne(TimeSpan.FromSeconds(10)); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) throw new IOException("Timed out waiting to save project layout.");
            var data = layout.Entries.Select(e => e switch
            {
                ProjectLayoutProject p => new EntryData("project", p.ProjectId, null, false, null),
                ProjectLayoutFolder f => new EntryData("folder", f.Id, f.Name, f.IsExpanded, f.Projects.ToArray()),
                _ => throw new InvalidDataException("Unknown project layout entry.")
            });
            File.WriteAllText(temporary, JsonSerializer.Serialize(data));
            File.Move(temporary, path, true);
        }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            finally { if (acquired) mutex.ReleaseMutex(); }
        }
    }

    private sealed record EntryData(string Kind, Guid Id, string? Name, bool Expanded, Guid[]? Projects);
}
