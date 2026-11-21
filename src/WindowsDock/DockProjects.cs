namespace WindowsDock;

internal enum ProjectResourceKind { Canvas, Contact, Note, VoiceMemo, Reminder, Workspace }
internal sealed record ProjectResource(ProjectResourceKind Kind, string Target, string Label, Guid? Space = null)
{
    public override string ToString() => Kind + " · " + Label;
}
internal sealed record DockProject(Guid Id, string Name, string? Repository, ProjectResource[] Links);

internal static class DockProjects
{
    private const string FileName = "projects.json";
    internal static DockProject[] Load() => DockData.Read<DockProject[]>(FileName) ?? [];

    internal static DockProject Add(string name)
    {
        var project = new DockProject(Guid.NewGuid(), DockDeskspaces.Label(name), null, []);
        DockData.Update<DockProject[]>(FileName, current => [.. current ?? [], project]);
        return project;
    }

    internal static void Change(Guid id, Func<DockProject, DockProject> edit) => DockData.Update<DockProject[]>(FileName, current =>
    {
        var projects = current ?? [];
        if (!projects.Any(project => project.Id == id))
            throw new ArgumentException("This project has been removed.");
        return projects.Select(project => project.Id == id ? edit(project) : project).ToArray();
    });

    internal static void Link(Guid id, ProjectResource resource) => Change(id, project => project with
    {
        Links = [.. project.Links.Where(link => link.Kind != resource.Kind || link.Target != resource.Target || link.Space != resource.Space), resource]
    });

    internal static void Unlink(Guid id, ProjectResource resource) => Change(id,
        project => project with { Links = project.Links.Where(link => link != resource).ToArray() });

    internal static void Remove(Guid id) => DockData.Update<DockProject[]>(FileName,
        current => (current ?? []).Where(project => project.Id != id).ToArray());
}
