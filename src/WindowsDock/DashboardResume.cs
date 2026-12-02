using System.IO;
using System.Windows.Threading;

namespace WindowsDock;

/// <summary>Where the dashboard was when it was put away: the page, which assistant and chat, and how far down.</summary>
internal sealed record DashboardViewState(string Page, int AssistantRole, Guid? Chat, double Scroll, DateTimeOffset Saved,
    bool Temporary = false, bool Compact = false, AgentProvider? CodingProvider = null, string? CodingId = null);

// Keep the live view during a temporary hide. The short-lived checkpoint also restores the page/chat if the
// controller has to recreate its process during that interval. Older checkpoints start on the main dashboard.
public partial class DashboardWindow
{
    private const string ViewStateFile = "dashboard-view.json";

    private void SaveViewState()
    {
        if (!pageInitialized)
            return;
        var chat = currentPage == DashboardPage.Assistant ? assistantConversations[assistantRole] : null;
        var state = new DashboardViewState(currentPage.ToString(), assistantRole,
            chat is { Turns.Count: > 0 } ? chat.Id : null, PageScroll.VerticalOffset, DateTimeOffset.UtcNow,
            dockReturn.Pending, compactAgents, selectedAgent?.Item1, selectedAgent?.Item2);
        try { DockData.Save(ViewStateFile, state); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>
    /// Picks up the saved spot for a dashboard that has not shown a page yet. Returns the scroll offset to restore
    /// once the page is laid out, or null when there is nothing recent to resume.
    /// </summary>
    private double? RestoreViewState()
    {
        if (pageInitialized)
            return null;
        var state = DockData.Read<DashboardViewState>(ViewStateFile);
        if (state is not { Temporary: true } || !DockReturnWindow.IsRecent(state.Saved, DateTimeOffset.UtcNow) ||
            !Enum.TryParse<DashboardPage>(state.Page, out var page) || !Enum.IsDefined(page))
            return null;
        lastDashboardPage = page;
        compactAgents = state.Compact && page == DashboardPage.Agents;
        dockReturn.Hide(ReturnClock() - (long)(DateTimeOffset.UtcNow - state.Saved).TotalMilliseconds);
        if (state.CodingProvider is { } provider && !string.IsNullOrEmpty(state.CodingId)) selectedAgent = (provider, state.CodingId);
        if (state.AssistantRole >= 0 && state.AssistantRole < assistantConversations.Length)
            assistantRole = state.AssistantRole;
        if (page == DashboardPage.Assistant && state.Chat is { } id &&
            assistantConversations[assistantRole].Turns.Count == 0)
        {
            try
            {
                if (DockChats.Load().FirstOrDefault(item => item.Id == id && !item.Hidden) is { } saved)
                    assistantConversations[assistantRole] = ResumedConversation(saved);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
        return Math.Max(0, state.Scroll);
    }

    private static AssistantConversation ResumedConversation(SavedChat saved)
    {
        var source = Array.FindIndex(AssistantSources, item => item.Provider == saved.Provider);
        var conversation = new AssistantConversation { Id = saved.Id, SourceIndex = Math.Max(0, source), Saved = saved };
        conversation.Turns.AddRange(saved.Turns);
        return conversation;
    }

    private void RestoreScroll(double? offset)
    {
        if (offset is not > 0)
            return;
        Dispatcher.InvokeAsync(() => PageScroll.ScrollToVerticalOffset(offset.Value), DispatcherPriority.Loaded);
    }
}
