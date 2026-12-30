using System.Text.Json;
using Microsoft.Extensions.AI;

namespace PromptLab;

public sealed record PromptStyle(
    string Name,
    Func<string, ChatMessage[]> Build,
    Func<string, string?> Parse,
    ChatResponseFormat? Format = null)
{
    private const string Task =
        "Classify the customer message as exactly one of: Complaint, Question, Praise, Request.";

    // Three examples that are NOT in messages.json.
    private const string Examples = """
        Message: The charger stopped working after one day.
        Label: Complaint

        Message: هل لديكم فرع في الإسكندرية؟
        Label: Question

        Message: Please add a second user to my account.
        Label: Request
        """;

    // The same three examples plus one for Praise, in the order of Labels.All.
    private const string ExamplesPerLabel = """
        Message: The charger stopped working after one day.
        Label: Complaint

        Message: هل لديكم فرع في الإسكندرية؟
        Label: Question

        Message: تجربة رائعة، شكراً على حسن تعاملكم.
        Label: Praise

        Message: Please add a second user to my account.
        Label: Request
        """;

    private static readonly JsonElement Schema = JsonSerializer.SerializeToElement(new
    {
        type = "object",
        properties = new { label = new { type = "string", @enum = Labels.All } },
        required = new[] { "label" },
        additionalProperties = false,
    });

    public static readonly PromptStyle[] All =
    [
        new("zero-shot",
            text => [User($"{Task}\nReply with the label only.\n\nMessage: {text}\nLabel:")],
            Labels.FromText),
        new("few-shot",
            text => [User($"{Task}\nReply with the label only.\n\n{Examples}\n\nMessage: {text}\nLabel:")],
            Labels.FromText),
        new("system+json",
            text =>
            [
                new(ChatRole.System, $$"""
                    You are a customer message classifier. {{Task}}
                    The message may be in English or Arabic.
                    - Complaint: reports a problem or dissatisfaction.
                    - Question: asks for information.
                    - Praise: expresses satisfaction or thanks.
                    - Request: asks you to do something.
                    Reply only with JSON: {"label": "<one of the four>"}
                    """),
                User(text),
            ],
            Labels.FromJson,
            ChatResponseFormat.ForJsonSchema(Schema)),
        new("few-shot-4",
            text => [User($"{Task}\nReply with the label only.\n\n{ExamplesPerLabel}\n\nMessage: {text}\nLabel:")],
            Labels.FromText),
    ];

    private static ChatMessage User(string text) => new(ChatRole.User, text);
}
