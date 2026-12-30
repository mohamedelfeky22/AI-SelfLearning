using Microsoft.Extensions.AI;

namespace Chat;

public sealed record TrimResult(List<ChatMessage> Messages, int DroppedMessages, bool Summarized);

/// <summary>
/// History layout: [system prompt, optional "earlier conversation" message, turns...].
/// The functions never change the list they are given.
/// </summary>
public static class HistoryTrimmer
{
    public const string SummaryPrefix = "Earlier conversation: ";

    /// <summary>
    /// A rough guess, not a tokenizer: about 4 characters per token for ASCII text,
    /// 2 for other scripts such as Arabic, plus 4 tokens of overhead per message.
    /// </summary>
    public static int Estimate(string text)
    {
        var ascii = text.Count(char.IsAscii);
        return (int)Math.Ceiling(ascii / 4.0 + (text.Length - ascii) / 2.0);
    }

    public static int Estimate(IEnumerable<ChatMessage> messages) => messages.Sum(m => Estimate(m.Text) + 4);

    /// <summary>
    /// If the history is over budget: drop the oldest turns, then let <paramref name="summarize"/>
    /// turn them (and any previous summary) into one message. The newest turn is always kept.
    /// </summary>
    /// <param name="summaryBudget">Tokens set aside for the summary message.</param>
    public static async Task<TrimResult> FitAsync(
        IReadOnlyList<ChatMessage> history,
        int budget,
        int summaryBudget,
        Func<string?, IReadOnlyList<ChatMessage>, Task<string>> summarize)
    {
        if (Estimate(history) <= budget) return new([.. history], 0, false);

        var system = history[0];
        var oldSummary = history.Count > 1 && IsSummary(history[1]) ? history[1] : null;
        var turns = history.Skip(oldSummary is null ? 1 : 2).ToList();
        var newestTurn = turns.FindLastIndex(m => m.Role == ChatRole.User);

        // Drop whole turns (a user message and the replies to it), oldest first.
        var drop = 0;
        var room = budget - summaryBudget - Estimate([system]);
        while (drop < newestTurn && Estimate(turns.Skip(drop)) > room)
        {
            do drop++;
            while (drop < newestTurn && turns[drop].Role != ChatRole.User);
        }
        if (drop == 0) return new([.. history], 0, false); // only the newest turn is left

        var summary = (await summarize(oldSummary?.Text[SummaryPrefix.Length..], turns.Take(drop).ToList())).Trim();

        List<ChatMessage> result = [system];
        if (summary.Length > 0) result.Add(new(ChatRole.System, Cut(SummaryPrefix + summary, summaryBudget - 4)));
        result.AddRange(turns.Skip(drop));
        return new(result, drop, summary.Length > 0);
    }

    private static bool IsSummary(ChatMessage m) => m.Role == ChatRole.System && m.Text.StartsWith(SummaryPrefix);

    /// <summary>A model can ignore the requested length, so the summary is cut to its share.</summary>
    private static string Cut(string text, int tokens)
    {
        while (text.Length > SummaryPrefix.Length && Estimate(text) > tokens) text = text[..(text.Length * 9 / 10)];
        return text;
    }
}
