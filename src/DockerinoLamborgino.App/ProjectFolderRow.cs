namespace DockerinoLamborgino.App;

public sealed record ProjectFolderRow(Guid Id, string Name, bool Expanded, IReadOnlyList<Guid> ProjectIds)
{
    public string Chevron => Expanded ? "▾" : "▸";
}
