using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace WindowsDock;

public partial class DashboardWindow
{
    private sealed class AssistantChatView(AssistantConversation chat, FrameworkElement page, CancellationTokenSource lifetime,
        Func<bool> busy, Func<Task> retry, Action<string> status,
        Action<Window, CanvasAssistantContext?, Func<AssistantConversation, AssistantChatView>> rebind)
    {
        internal AssistantConversation Chat { get; } = chat;
        internal FrameworkElement Page { get; } = page;
        internal CancellationTokenSource Lifetime { get; } = lifetime;
        internal Func<bool> Busy { get; } = busy;
        internal Func<Task> Retry { get; } = retry;
        internal Action<string> Status { get; } = status;
        internal Action<Window, CanvasAssistantContext?, Func<AssistantConversation, AssistantChatView>> Rebind { get; } = rebind;
        internal ContentControl? Host { get; set; }
        internal Window? Owner { get; set; }
        internal Guid? Board { get; set; }
        internal int Slot { get; set; }
        internal bool OwnerClosed { get; set; }
        internal bool Ready { get; set; }
        internal string Outcome { get; set; } = "Reply ready";
        internal Action? Stop { get; set; }
        internal string Stage { get; set; } = "Working";
        internal Action? Open { get; set; }
    }
    private readonly Dictionary<Guid, AssistantChatView> assistantChatViews = [];
    private readonly List<WeakReference<Button>> backgroundRepliesButtons = [];

    private FrameworkElement BuildAssistantConversation(CancellationToken cancellation, int slot, Window window, CanvasAssistantContext? canvasContext)
    {
        var host = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        AssistantConversation Current() => canvasContext == null ? assistantConversations[slot] : CanvasConversation(canvasContext.BoardId, slot);
        AssistantChatView Show(AssistantConversation next)
        {
            if (canvasContext == null) assistantConversations[slot] = next; else canvasConversations[(canvasContext.BoardId, slot)] = next;
            if (!assistantChatViews.TryGetValue(next.Id, out var view))
            {
                var viewLifetime = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
                view = BuildAssistantConversationPage(viewLifetime, slot, window, canvasContext, next, Show);
                assistantChatViews[next.Id] = view;
            }
            if (view.Host != null && view.Host != host) view.Host.Content = null;
            view.Host = host; view.Owner = window; view.OwnerClosed = false; view.Slot = slot; view.Board = canvasContext?.BoardId; view.Ready = false;
            view.Rebind(window, canvasContext, Show);
            view.Open = () =>
            {
                if (view.Board is { } board)
                {
                    canvasConversations[(board, slot)] = next;
                    DockData.Update<Dictionary<Guid, int>>("canvas-chat-agents.json", values => { values ??= []; values[board] = slot; return values; });
                    ShowProjectCanvas(null, board, true);
                }
                else { assistantConversations[slot] = next; assistantRole = slot; ShowAssistantWidget(); }
                if (view.Host?.Content != view.Page && view.OwnerClosed == false) Show(next);
                view.Ready = false; RefreshBackgroundReplies();
            };
            host.Content = view.Page;
            RefreshBackgroundReplies(); TrimAssistantChatViews(); return view;
        }
        window.Closed += (_, _) =>
        {
            foreach (var view in assistantChatViews.Values.Where(view => view.Host == host)) view.OwnerClosed = true;
            TrimAssistantChatViews();
        };
        Show(Current()); return canvasContext == null ? FillPage(host) : host;
    }

    private Button BackgroundRepliesButton()
    {
        Button? target = null;
        target = ActionButton("Background replies", () =>
        {
            var menu = new ContextMenu();
            foreach (var view in assistantChatViews.Values.Where(view => view.Busy() || view.Ready).ToArray())
            {
                var title = view.Chat.Saved?.Title ?? DockChats.Title(view.Chat.Turns.ToArray());
                if (title.Length > 45) title = title[..44] + "…";
                var entry = new MenuItem { Header = $"{AssistantPersonas.All[view.Slot].Name} · {title}\n{(view.Busy() ? view.Stage : view.Outcome)}" };
                entry.Click += (_, _) => { try { view.Open?.Invoke(); } catch (Exception error) when (DockActions.IsActionError(error)) { ShowOwnedMessage(error.Message); } };
                menu.Items.Add(entry);
                if (view.Busy())
                {
                    var stop = new MenuItem { Header = "Stop · " + title }; stop.Click += (_, _) => view.Stop?.Invoke(); menu.Items.Add(stop);
                }
            }
            if (target == null) return;
            target.ContextMenu = menu; menu.PlacementTarget = target; menu.IsOpen = true;
        });
        backgroundRepliesButtons.Add(new(target)); RefreshBackgroundReplies(); return target;
    }

    private void RefreshBackgroundReplies()
    {
        var running = assistantChatViews.Values.Count(view => view.Busy());
        var ready = assistantChatViews.Values.Count(view => view.Ready);
        for (var index = backgroundRepliesButtons.Count - 1; index >= 0; index--)
        {
            if (!backgroundRepliesButtons[index].TryGetTarget(out var button)) { backgroundRepliesButtons.RemoveAt(index); continue; }
            button.Visibility = running + ready > 0 ? Visibility.Visible : Visibility.Collapsed;
            button.Content = running > 0 ? $"{running} working" : $"{ready} ready";
            AutomationProperties.SetName(button, "Background replies");
            button.ToolTip = "Replies continue when you leave. Return to a chat or stop a request.";
        }
    }

    private void TrimAssistantChatViews()
    {
        Dispatcher.BeginInvoke(() =>
        {
            foreach (var view in assistantChatViews.Values.Where(view => !view.Busy() &&
                desktopChat?.Binding.Host != view.Page &&
                (view.OwnerClosed || view.Host?.Content != view.Page) && !view.Ready && view.Chat.Actions.Length == 0 && view.Chat.Handoff == null).ToArray())
            {
                assistantChatViews.Remove(view.Chat.Id); view.Lifetime.Cancel(); view.Lifetime.Dispose();
            }
        }, System.Windows.Threading.DispatcherPriority.Background);
    }
}
