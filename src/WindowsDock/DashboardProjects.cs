using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WindowsDock;

public partial class DashboardWindow
{
    private void ShowProjects() => ShowProjects(null);

    private void ShowProjects(Guid? selected)
    {
        var (window, content, _) = CreateDockPanel("Projects", "", 680, 0xE8B7, accent, widget: true, height: 560);
        var feedback = Text("", 12, AssistantSecondary);
        feedback.TextWrapping = TextWrapping.Wrap;
        var projects = DockProjects.Load();
        var choices = new ComboBox { ItemsSource = projects, DisplayMemberPath = nameof(DockProject.Name) };
        AutomationProperties.SetName(choices, "Project to open");
        var title = Field("New project name", 100);
        title.Tag = "Project name";
        var create = new StackPanel { Visibility = projects.Length == 0 ? Visibility.Visible : Visibility.Collapsed };
        create.Children.Add(title);
        create.Children.Add(ActionButton("Create project", () => Run(() => ShowProjects(DockProjects.Add(title.Text).Id))));
        var top = new DockPanel();
        var add = QuietButton("New project", () => { create.Visibility = Visibility.Visible; title.Focus(); });
        DockPanel.SetDock(add, Dock.Right);
        top.Children.Add(add);
        top.Children.Add(choices);
        content.Children.Add(top);
        content.Children.Add(create);
        content.Children.Add(feedback);
        var details = new StackPanel();
        content.Children.Add(details);
        choices.SelectionChanged += (_, _) => Render();
        choices.SelectedItem = projects.FirstOrDefault(project => project.Id == selected) ?? projects.FirstOrDefault();
        window.Show();

        void Render()
        {
            details.Children.Clear();
            if (choices.SelectedItem is not DockProject project)
                return;
            var rename = Field("Project name", 100);
            rename.Text = project.Name;
            var renameForm = new StackPanel { Visibility = Visibility.Collapsed };
            renameForm.Children.Add(rename);
            renameForm.Children.Add(QuietButton("Save name", () => Run(() =>
            {
                DockProjects.Change(project.Id, saved => saved with { Name = DockDeskspaces.Label(rename.Text) });
                ShowProjects(project.Id);
            })));
            details.Children.Add(QuietButton("Rename project", () => { renameForm.Visibility = Visibility.Visible; rename.Focus(); }));
            details.Children.Add(renameForm);
            details.Children.Add(ActionButton(project.Repository == null ? "Choose repository" : "Open repository", () => Run(() =>
            {
                if (project.Repository != null)
                {
                    if (!Directory.Exists(project.Repository))
                        throw new IOException("This repository folder is unavailable.");
                    OpenTarget(project.Repository);
                    return;
                }
                var picker = new OpenFolderDialog { Title = "Choose project repository" };
                if (picker.ShowDialog(DialogOwner(window)) == true)
                {
                    if (!DockCodingJob.IsWorkspace(picker.FolderName))
                        throw new ArgumentException("Choose a local Git repository.");
                    DockProjects.Change(project.Id, saved => saved with { Repository = picker.FolderName });
                    ShowProjects(project.Id);
                }
            })));
            if (project.Repository != null)
                details.Children.Add(QuietButton("Unlink repository", () => Run(() =>
                {
                    DockProjects.Change(project.Id, saved => saved with { Repository = null });
                    ShowProjects(project.Id);
                })));
            foreach (var link in project.Links)
                details.Children.Add(DeskRow(ActionButton(link.Label, () => Run(() => Open(link))), () => Run(() =>
                {
                    DockProjects.Unlink(project.Id, link);
                    ShowProjects(project.Id);
                }), "Unlink " + link.Label));
            var resources = new List<ProjectResource>();
            resources.AddRange(DockDeskspaces.ListCanvases().Select(entry => new ProjectResource(ProjectResourceKind.Canvas,
                entry.Canvas.Id.ToString("D"), entry.Canvas.Name, entry.SpaceId)));
            resources.AddRange(DockDeskspaces.People().Select(person => new ProjectResource(ProjectResourceKind.Contact, person.Id.ToString("D"), person.Name)));
            resources.AddRange(DockNotes.Load().Select(note => new ProjectResource(ProjectResourceKind.Note, note.Id.ToString("D"), DockNotes.Title(note))));
            resources.AddRange(DockVoiceMemos.Load().Select(memo => new ProjectResource(ProjectResourceKind.VoiceMemo, memo.Id.ToString("D"), memo.Title)));
            resources.AddRange(DockReminders.Load().Select(reminder => new ProjectResource(ProjectResourceKind.Reminder, JsonSerializer.Serialize(reminder), reminder.Title)));
            resources.AddRange(Workspaces().Select(workspace => new ProjectResource(ProjectResourceKind.Workspace, workspace.Name, workspace.Name)));
            var available = resources.Where(resource => !project.Links.Any(link => link.Kind == resource.Kind && link.Target == resource.Target && link.Space == resource.Space))
                .OrderBy(resource => resource.Kind).ThenBy(resource => resource.Label).ToArray();
            var picker = new ComboBox { ItemsSource = available, SelectedIndex = 0 };
            AutomationProperties.SetName(picker, "Project linked item");
            details.Children.Add(Labeled("Link an existing item", picker));
            details.Children.Add(ActionButton("Link item", () => Run(() =>
            {
                if (picker.SelectedItem is not ProjectResource resource)
                    throw new ArgumentException("Choose an item to link.");
                DockProjects.Link(project.Id, resource);
                ShowProjects(project.Id);
            })));
            details.Children.Add(QuietButton("New standalone canvas", () => Run(() =>
            {
                var board = DockDeskspaces.AddCanvas(null, DockDeskspaces.Clip(project.Name + " board", 100));
                DockProjects.Link(project.Id, new(ProjectResourceKind.Canvas, board.Id.ToString("D"), board.Name));
                ShowProjectCanvas(null, board.Id);
            })));
            var removeArmed = false;
            var remove = QuietButton("Delete project");
            remove.Click += (_, _) => Run(() =>
            {
                if (!removeArmed) { removeArmed = true; remove.Content = "Confirm delete project"; return; }
                DockProjects.Remove(project.Id);
                ShowProjects();
            });
            details.Children.Add(remove);
        }

        void Open(ProjectResource link)
        {
            switch (link.Kind)
            {
                case ProjectResourceKind.Canvas:
                    var location = DockDeskspaces.LocateCanvas(Guid.Parse(link.Target));
                    if (location == null)
                        throw new IOException("This canvas is unavailable.");
                    ShowProjectCanvas(location.SpaceId, Guid.Parse(link.Target));
                    break;
                case ProjectResourceKind.Contact: ShowDeskPeople(null, selected: Guid.Parse(link.Target)); break;
                case ProjectResourceKind.Note: ShowDeskNote(null, Guid.Parse(link.Target)); break;
                case ProjectResourceKind.VoiceMemo: ShowVoiceMemos(Guid.Parse(link.Target)); break;
                case ProjectResourceKind.Reminder:
                    var reminder = JsonSerializer.Deserialize<Reminder>(link.Target)!;
                    if (!DockReminders.Load().Contains(reminder))
                        throw new ArgumentException("This reminder has been changed or removed. Link its current version from the project page.");
                    var (dialog, body, _) = CreateDockPanel("Project reminder", "", 460, 0xE787, accent,
                        backAction: () => ShowProjects(choices.SelectedItem is DockProject project ? project.Id : null));
                    body.Children.Add(Text(reminder.Title, 16, AssistantInk));
                    body.Children.Add(Text(reminder.Date.ToString("g"), 13, AssistantSecondary));
                    body.Children.Add(ActionButton("Open calendar", ShowMeetingWidget));
                    dialog.Show();
                    break;
                case ProjectResourceKind.Workspace:
                    var layouts = Workspaces().Where(workspace => workspace.Name == link.Target).ToArray();
                    if (layouts.Length != 1)
                        throw new ArgumentException("The linked window layout is unavailable or has been renamed.");
                    _ = LaunchWorkspaceAsync(layouts[0]);
                    break;
            }
        }

        void Run(Action action)
        {
            try { action(); }
            catch (Exception error) when (DockActions.IsActionError(error)) { feedback.Text = error.Message; }
        }
    }
}
