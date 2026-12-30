using Microsoft.Extensions.AI;

namespace TextCases;

public sealed record SentimentAnswer(string Sentiment);

public sealed class TextTasks(IChatClient chat)
{
    private static readonly ChatOptions Options = new() { Temperature = 0, Seed = 42, MaxOutputTokens = 500 };

    // GetResponseAsync<T> sends the schema as the output format. It fixes the shape of the JSON,
    // but the model does not read the field descriptions, so the rules can also be put in the prompt.
    public static readonly string Rules = $"""
        Rules:
        - vendor: the company that issued the document, exactly as written, in its original language.
        - date: always convert to yyyy-MM-dd. Numeric dates are day/month/year.
        - currency: one of these codes: {string.Join(", ", Validator.Currencies)}.
        - category: one of {string.Join(", ", Validator.Categories)}. Office is stationery and printer
          supplies, IT is software and servers, Utilities is electricity and water.
        - lineAmounts: the amount of each item line once, not the total. Empty if there are no item lines.
        """;

    public async Task<Invoice?> ExtractAsync(string document, bool withRules)
    {
        var rules = withRules ? Rules + "\n\n" : "";
        var response = await chat.GetResponseAsync<Invoice>(
            $"Extract the data from this invoice or letter. It may be in English or Arabic.\n\n{rules}Document:\n{document}", Options);
        return response.TryGetResult(out var invoice) ? invoice : null;
    }

    public async Task<string> SentimentAsync(string review)
    {
        var response = await chat.GetResponseAsync<SentimentAnswer>(
            $"Sentiment of this review: positive, negative or neutral (facts with no opinion are neutral).\n\n{review}", Options);
        return response.TryGetResult(out var answer) ? answer.Sentiment?.ToLowerInvariant() ?? "" : "";
    }

    public Task<string> SummarizeAsync(string document) =>
        AskAsync($"Summarize this document in one short English sentence. Reply with the sentence only.\n\n{document}");

    public Task<string> TranslateAsync(string arabic) =>
        AskAsync($"Translate from Arabic to English. Reply with the translation only.\n\n{arabic}");

    private async Task<string> AskAsync(string prompt) =>
        (await chat.GetResponseAsync(prompt, Options)).Text.Trim();
}
