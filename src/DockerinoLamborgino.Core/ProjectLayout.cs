namespace DockerinoLamborgino.Core;

/// <summary>A top-level project or a single-level visual folder.</summary>
public abstract record ProjectLayoutEntry;
public sealed record ProjectLayoutProject(Guid ProjectId) : ProjectLayoutEntry;
public sealed record ProjectLayoutFolder(Guid Id, string Name, bool IsExpanded, IReadOnlyList<Guid> Projects) : ProjectLayoutEntry;

/// <summary>Local presentation organization; project IDs need not currently be visible.</summary>
public sealed class ProjectLayout
{
    private readonly List<ProjectLayoutEntry> entries;

    public ProjectLayout(IEnumerable<ProjectLayoutEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        this.entries = entries.Select(Copy).ToList();
        Validate();
    }

    public IReadOnlyList<ProjectLayoutEntry> Entries => entries.Select(Copy).ToArray();

    public Guid CreateFolder(string name, int index)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        CheckIndex(index, entries.Count);
        var id = Guid.NewGuid();
        entries.Insert(index, new ProjectLayoutFolder(id, name.Trim(), false, []));
        return id;
    }

    public void RenameFolder(Guid folderId, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var index = FolderIndex(folderId);
        entries[index] = ((ProjectLayoutFolder)entries[index]) with { Name = name.Trim() };
    }

    public void SetExpanded(Guid folderId, bool expanded)
    {
        var index = FolderIndex(folderId);
        entries[index] = ((ProjectLayoutFolder)entries[index]) with { IsExpanded = expanded };
    }

    /// <summary>Replaces the folder with its projects, preserving their order.</summary>
    public void DeleteFolder(Guid folderId)
    {
        var index = FolderIndex(folderId);
        var folder = (ProjectLayoutFolder)entries[index];
        entries.RemoveAt(index);
        entries.InsertRange(index, folder.Projects.Select(id => new ProjectLayoutProject(id)));
    }

    /// <summary>Moves a top-level entry using an insertion index before removal.</summary>
    public bool MoveTopLevel(ProjectLayoutEntry entry, int insertionIndex)
    {
        ArgumentNullException.ThrowIfNull(entry);
        CheckIndex(insertionIndex, entries.Count);
        var index = entries.FindIndex(e => SameIdentity(e, entry));
        if (index < 0) throw new ArgumentException("Entry not found.", nameof(entry));
        return DisplayOrderStore.Move(entries, entries[index], insertionIndex);
    }

    /// <summary>Moves a project to the top level or a folder; index is before removal.</summary>
    public bool MoveProject(Guid projectId, Guid? folderId, int insertionIndex)
    {
        var sourceTop = entries.FindIndex(e => e is ProjectLayoutProject p && p.ProjectId == projectId);
        var sourceFolder = entries.FindIndex(e => e is ProjectLayoutFolder f && f.Projects.Contains(projectId));
        if (sourceTop < 0 && sourceFolder < 0) throw new ArgumentException("Project not found.", nameof(projectId));
        var target = folderId is null ? -1 : FolderIndex(folderId.Value);
        var targetCount = target < 0 ? entries.Count : ((ProjectLayoutFolder)entries[target]).Projects.Count;
        CheckIndex(insertionIndex, targetCount);

        if (sourceTop >= 0 && target < 0)
            return DisplayOrderStore.Move(entries, entries[sourceTop], insertionIndex);
        if (sourceFolder == target && target >= 0)
        {
            var folder = (ProjectLayoutFolder)entries[target];
            var projects = folder.Projects.ToList();
            var moved = DisplayOrderStore.Move(projects, projectId, insertionIndex);
            entries[target] = folder with { Projects = projects };
            return moved;
        }

        if (sourceTop >= 0)
        {
            entries.RemoveAt(sourceTop);
            if (target > sourceTop) target--;
        }
        else
        {
            var source = (ProjectLayoutFolder)entries[sourceFolder];
            entries[sourceFolder] = source with { Projects = source.Projects.Where(id => id != projectId).ToArray() };
        }
        if (target < 0) entries.Insert(insertionIndex, new ProjectLayoutProject(projectId));
        else
        {
            var folder = (ProjectLayoutFolder)entries[target];
            var projects = folder.Projects.ToList();
            projects.Insert(insertionIndex, projectId);
            entries[target] = folder with { Projects = projects };
        }
        return true;
    }

    /// <summary>Adds previously unknown projects without removing temporarily unavailable ones.</summary>
    public void IncludeProjects(IEnumerable<Guid> projectIds)
    {
        ArgumentNullException.ThrowIfNull(projectIds);
        var known = entries.SelectMany(ProjectIds).ToHashSet();
        foreach (var id in projectIds)
        {
            if (id == Guid.Empty) throw new ArgumentException("Project IDs must not be empty.", nameof(projectIds));
            if (known.Add(id)) entries.Add(new ProjectLayoutProject(id));
        }
    }

    private void Validate()
    {
        var projects = new HashSet<Guid>();
        var folders = new HashSet<Guid>();
        foreach (var entry in entries)
        {
            if (entry is ProjectLayoutFolder folder &&
                (folder.Id == Guid.Empty || !folders.Add(folder.Id) || string.IsNullOrWhiteSpace(folder.Name)))
                throw new ArgumentException("Folders must have distinct non-empty IDs and names.");
            foreach (var id in ProjectIds(entry))
                if (id == Guid.Empty || !projects.Add(id))
                    throw new ArgumentException("Projects must have distinct non-empty IDs.");
        }
    }

    private int FolderIndex(Guid id)
    {
        var index = entries.FindIndex(e => e is ProjectLayoutFolder f && f.Id == id);
        return index >= 0 ? index : throw new ArgumentException("Folder not found.", nameof(id));
    }

    private static void CheckIndex(int index, int count)
    {
        if (index < 0 || index > count) throw new ArgumentOutOfRangeException(nameof(index));
    }

    private static IEnumerable<Guid> ProjectIds(ProjectLayoutEntry entry) => entry switch
    {
        ProjectLayoutProject p => [p.ProjectId],
        ProjectLayoutFolder f => f.Projects,
        _ => throw new ArgumentException("Unknown layout entry.")
    };

    private static ProjectLayoutEntry Copy(ProjectLayoutEntry entry) => entry switch
    {
        ProjectLayoutProject p => p,
        ProjectLayoutFolder f when f.Projects is not null => f with { Projects = f.Projects.ToArray() },
        _ => throw new ArgumentException("Invalid layout entry.")
    };

    private static bool SameIdentity(ProjectLayoutEntry a, ProjectLayoutEntry b) => (a, b) switch
    {
        (ProjectLayoutProject x, ProjectLayoutProject y) => x.ProjectId == y.ProjectId,
        (ProjectLayoutFolder x, ProjectLayoutFolder y) => x.Id == y.Id,
        _ => false
    };
}
