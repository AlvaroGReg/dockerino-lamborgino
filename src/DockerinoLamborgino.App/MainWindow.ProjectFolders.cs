using System.Windows;
using DockerinoLamborgino.Core;

namespace DockerinoLamborgino.App;

public partial class MainWindow
{
    private void RebuildProjectRows(Guid? selectedId = null)
    {
        selectedId ??= (ProjectsList.SelectedItem as ProjectConfiguration)?.Id;
        var byId = projects.ToDictionary(p => p.Id);
        projectRows.Clear();
        if (projectLayout is null)
        {
            foreach (var project in projects) projectRows.Add(project);
        }
        else
        {
            foreach (var entry in projectLayout.Entries)
            {
                if (entry is ProjectLayoutProject project && byId.TryGetValue(project.ProjectId, out var item))
                    projectRows.Add(item);
                else if (entry is ProjectLayoutFolder folder)
                {
                    projectRows.Add(new ProjectFolderRow(folder.Id, folder.Name, folder.IsExpanded, folder.Projects));
                    if (folder.IsExpanded)
                        foreach (var id in folder.Projects)
                            if (byId.TryGetValue(id, out var child)) projectRows.Add(child);
                }
            }
        }
        ProjectsList.SelectedItem = projectRows.OfType<ProjectConfiguration>().FirstOrDefault(p => p.Id == selectedId);
    }

    private void ChangeLayout(Action<ProjectLayout> change)
    {
        if (projectLayout is null)
        {
            StatusText.Text = "Project layout is unavailable; reload it before making changes.";
            return;
        }
        try
        {
            var updated = new ProjectLayout(projectLayout.Entries);
            change(updated);
            projectLayoutStore.Save(updated);
            projectLayout = updated;
            RebuildProjectRows();
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or
                                   System.Text.Json.JsonException or ArgumentException)
        {
            StatusText.Text = $"Could not save project layout: {ex.Message}";
        }
    }

    private void CreateFolder(string name) =>
        ChangeLayout(layout => layout.CreateFolder(name, layout.Entries.Count));

    private void RenameFolder(Guid id, string name) =>
        ChangeLayout(layout => layout.RenameFolder(id, name));

    private void DeleteFolder(Guid id) =>
        ChangeLayout(layout => layout.DeleteFolder(id));

    private void SetFolderExpanded(Guid id, bool expanded) =>
        ChangeLayout(layout => layout.SetExpanded(id, expanded));

    private void MoveProjectToFolder(Guid projectId, Guid folderId, Guid? anchorId, bool after) =>
        ChangeLayout(layout =>
        {
            var folder = layout.Entries.OfType<ProjectLayoutFolder>().First(f => f.Id == folderId);
            var index = anchorId is null ? folder.Projects.Count : folder.Projects.ToList().IndexOf(anchorId.Value);
            if (index < 0) return;
            if (anchorId is not null && after) index++;
            layout.MoveProject(projectId, folderId, index);
        });

    private static int RootIndex(ProjectLayout layout, Guid? anchorId, bool after)
    {
        var entries = layout.Entries;
        if (anchorId is null) return entries.Count;
        for (var i = 0; i < entries.Count; i++)
            if (entries[i] is ProjectLayoutProject p && p.ProjectId == anchorId ||
                entries[i] is ProjectLayoutFolder f && f.Id == anchorId)
                return i + (after ? 1 : 0);
        return entries.Count;
    }

    private void MoveProjectToRoot(Guid id, Guid? anchorId, bool after) =>
        ChangeLayout(layout => layout.MoveProject(id, null, RootIndex(layout, anchorId, after)));

    private void MoveFolderToRoot(Guid id, Guid? anchorId, bool after) =>
        ChangeLayout(layout =>
        {
            var folder = layout.Entries.OfType<ProjectLayoutFolder>().First(f => f.Id == id);
            layout.MoveTopLevel(folder, RootIndex(layout, anchorId, after));
        });
}
