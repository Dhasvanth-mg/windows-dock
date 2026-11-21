using System.Windows;
using System.Windows.Controls;

namespace WindowsDock;

public partial class DashboardWindow
{
    private void ShowCanvasTask(Guid? space, Guid boardId, Guid[] selected)
    {
        var board = DockDeskspaces.FindCanvas(space, boardId);
        if (board == null)
            return;
        var items = board.Items.Where(item => selected.Contains(item.Id) && !string.IsNullOrWhiteSpace(item.Text)).ToArray();
        var (window, content, _) = CreateDockPanel("Task from canvas", board.Name, 600, 0xEAB7, accent,
            backAction: () => ShowProjectCanvas(space, boardId), backLabel: "Back to canvas");
        var brief = Field("Canvas agent brief", AssistantMessageLimit);
        brief.AcceptsReturn = true;
        brief.TextWrapping = TextWrapping.Wrap;
        brief.Height = 160;
        brief.Text = DockDeskspaces.Clip("Board: " + board.Name + "\n\n" + string.Join("\n\n", items.Select(item => item.Text)), AssistantMessageLimit);
        var roles = new[] { "writing", "research", "housekeeping", "coding" };
        var role = new ComboBox { ItemsSource = new[] { "Scribe · Writing", "Lark · Research", "Fern · Planning", "Bolt · Coding" }, SelectedIndex = 0 };
        var provider = new ComboBox { ItemsSource = AssistantSources.Select(source => source.Label).ToArray(), SelectedIndex = 5 };
        var model = Field("Task model (optional)", 128);
        var feedback = Text("", 12, AssistantSecondary);
        feedback.TextWrapping = TextWrapping.Wrap;
        string? workspace = null;
        var folder = QuietButton("Choose coding project", () =>
        {
            workspace = PickCodingWorkspace(DialogOwner(window));
            feedback.Text = workspace ?? "";
        });
        role.SelectionChanged += (_, _) =>
        {
            var coding = role.SelectedIndex == 3;
            folder.Visibility = coding ? Visibility.Visible : Visibility.Collapsed;
            provider.IsEnabled = !coding;
            if (coding)
                provider.SelectedIndex = 5;
        };
        folder.Visibility = Visibility.Collapsed;
        content.Children.Add(Labeled("Task brief", brief));
        content.Children.Add(Labeled("Specialist", role));
        content.Children.Add(Labeled("Provider", provider));
        content.Children.Add(Labeled("Model", model));
        content.Children.Add(folder);
        content.Children.Add(ActionButton("Start background task", () =>
        {
            try
            {
                if (string.IsNullOrWhiteSpace(brief.Text))
                    throw new ArgumentException("Describe the task first.");
                var source = AssistantSources[provider.SelectedIndex];
                var connection = new JobProvider(source.Provider, string.IsNullOrWhiteSpace(model.Text) ? source.Model : model.Text.Trim());
                QueueAssistantJob(new(roles[role.SelectedIndex], brief.Text), workspace,
                    connection.SendAsync, new(space, boardId, selected), connection);
                ShowAssistantJobs();
            }
            catch (Exception error) when (DockActions.IsActionError(error)) { feedback.Text = error.Message; }
        }));
        content.Children.Add(feedback);
        window.Show();
    }

    private void AddJobResultToCanvas(DockJob job)
    {
        if (job.Canvas is not { } target || string.IsNullOrWhiteSpace(job.Result))
            throw new ArgumentException("This job has no board result.");
        var source = "dock-job:" + job.Id.ToString("D");
        var location = DockDeskspaces.LocateCanvas(target.Board) ?? throw new ArgumentException("The source board is unavailable.");
        DockDeskspaces.ChangeCanvas(location.SpaceId, target.Board, board =>
        {
            if (board.Items.Any(item => item.Source == source))
                return board;
            var bounds = DockCanvasEditing.Bounds(board.Items);
            var item = DockCanvas.Create(DeskItemKind.Text, bounds.IsEmpty ? 24 : bounds.Right + 32,
                bounds.IsEmpty ? 24 : bounds.Top, job.Specialist + "\n\n" + job.Result) with { Width = 420, Height = 320, Source = source };
            return board with { Items = [.. board.Items, item] };
        });
        ShowProjectCanvas(location.SpaceId, target.Board);
    }
}
