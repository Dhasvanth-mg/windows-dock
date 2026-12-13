using System.Windows;

namespace WindowsDock;

public partial class DashboardWindow
{
    private ChatReplyView CreateChatReply(int turn = 0, Action<string, string>? save = null) =>
        new(FontFamily, AssistantInk, AssistantSecondary, AssistantRule, ControlFill,
            (label, action) => ActionButton(label, action), OpenTarget, text =>
            { try { Clipboard.SetText(text); } catch (System.Runtime.InteropServices.COMException) { } }, turn, save);

    private FrameworkElement FormatChatReply(string text, int turn, Action<string, string> save)
    {
        var view = CreateChatReply(turn, save); view.Text = text; return view;
    }
}
