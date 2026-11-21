using System.Threading;
using System.Threading.Tasks;

namespace WindowsDock;

internal sealed record JobProvider(AssistantProvider Provider, string Model)
{
    internal async Task<string> SendAsync(string instructions, IReadOnlyList<(bool User, string Text)> messages, CancellationToken token)
    {
        if (Provider is AssistantProvider.CodexCli or AssistantProvider.ClaudeCode)
            return await CodingSummaryClient.ChatAsync(Provider, Model, instructions, messages, token);
        if (Provider == AssistantProvider.Ollama)
            return await OllamaTextModel.Local.ChatAsync(Model, instructions, messages, token);
        if (Provider == AssistantProvider.ChatGptPlan)
        {
            var account = ChatGptPlan.Load().FirstOrDefault() ?? throw new InvalidOperationException("Connect your ChatGPT account in Assistants first.");
            return await ChatGptPlan.SendAsync(account, Model, instructions, messages.ToArray(), token);
        }
        var variable = Provider switch
        {
            AssistantProvider.Gemini => "GEMINI_API_KEY", AssistantProvider.Groq => "GROQ_API_KEY",
            AssistantProvider.Grok => "XAI_API_KEY", AssistantProvider.ClaudeApi => "ANTHROPIC_API_KEY", _ => ""
        };
        var key = DockCredentials.Read(Provider) ?? Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("Save this provider's API key in Assistants first.");
        return await TextModelClient.SendChat(Provider, Model, key, messages.ToArray(), token, instructions);
    }
}
