using Microsoft.Extensions.AI;

namespace Chat;

public static class Summarizer
{
    public static async Task<string> SummarizeAsync(
        IChatClient client, string? previous, IReadOnlyList<ChatMessage> dropped, int maxTokens)
    {
        // A previous summary is just more text to condense. No placeholder when there is none:
        // a small model answered about the placeholder instead of summarizing.
        var lines = dropped.Select(m => $"{m.Role}: {m.Text}");
        if (previous is not null) lines = lines.Prepend($"Earlier notes: {previous}");

        ChatMessage[] messages =
        [
            new(ChatRole.System, $"""
                You write memory notes about a conversation between a user and an assistant.
                Write at most {maxTokens / 2} words. First list every fact the user gave about
                themselves and their plans (names, numbers, dates), then the topics discussed.
                Reply with the notes only.
                """),
            new(ChatRole.User, $"<conversation>\n{string.Join("\n", lines)}\n</conversation>"),
        ];
        var options = new ChatOptions { Temperature = 0, Seed = 42, MaxOutputTokens = maxTokens };
        return (await client.GetResponseAsync(messages, options)).Text;
    }
}
