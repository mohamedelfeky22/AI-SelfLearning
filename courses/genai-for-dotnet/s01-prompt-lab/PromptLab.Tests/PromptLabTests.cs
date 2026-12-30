using System.Text.Json;
using System.Text.RegularExpressions;
using PromptLab;

public class PromptLabTests
{
    [Theory]
    [InlineData("Complaint", "Complaint")]
    [InlineData(" praise.\n", "Praise")]
    [InlineData("Label: **Request**", "Request")]
    [InlineData("Complaint or Request", null)]
    [InlineData("Questions", null)]
    [InlineData("", null)]
    public void FromText_accepts_exactly_one_label(string answer, string? expected) =>
        Assert.Equal(expected, Labels.FromText(answer));

    [Theory]
    [InlineData("""{"label":"Question"}""", "Question")]
    [InlineData("""{ "label": "Praise" }""", "Praise")]
    [InlineData("""{"label":"question"}""", null)]
    [InlineData("""{"label":"Other"}""", null)]
    [InlineData("""{"label":"Praise","why":"x"}""", null)]
    [InlineData("""{"label":1}""", null)]
    [InlineData("""["Praise"]""", null)]
    [InlineData("""Sure! {"label":"Praise"}""", null)]
    public void FromJson_is_strict(string answer, string? expected) =>
        Assert.Equal(expected, Labels.FromJson(answer));

    [Fact]
    public void Dataset_has_12_messages_with_3_per_label()
    {
        var messages = JsonSerializer.Deserialize<List<Message>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "messages.json")), JsonSerializerOptions.Web)!;

        Assert.Equal(12, messages.Count);
        Assert.All(Labels.All, label => Assert.Equal(3, messages.Count(m => m.Label == label)));
    }

    [Fact]
    public void Examples_in_prompts_are_not_in_the_dataset()
    {
        var messages = JsonSerializer.Deserialize<List<Message>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "messages.json")), JsonSerializerOptions.Web)!;
        Assert.All(PromptStyle.All, style =>
        {
            var prompt = string.Join("\n", style.Build("x").Select(m => m.Text));
            Assert.All(messages, m => Assert.DoesNotContain(m.Text, prompt));
        });
    }

    [Fact]
    public void FewShot4_has_exactly_one_example_per_label()
    {
        var prompt = PromptStyle.All.Single(s => s.Name == "few-shot-4").Build("x")[0].Text;

        Assert.All(Labels.All, label => Assert.Single(Regex.Matches(prompt, $"Label: {label}")));
    }

    [Fact]
    public void Run_reports_accuracy_and_missing_usage()
    {
        var message = new Message("t", "Praise");
        var run = new Run("m", "s",
        [
            new(message, "Praise", "Praise", 1, 10, 2),
            new(message, "?", null, 3, null, 2),
        ]);

        Assert.Equal(1, run.Correct);
        Assert.Equal(1, run.Unparsed);
        Assert.Equal(2, run.AverageSeconds);
        Assert.Null(run.InputTokens);
        Assert.Equal(4, run.OutputTokens);
    }
}
