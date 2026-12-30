using Chat;
using Microsoft.Extensions.AI;

public class HistoryTrimmerTests
{
    private static readonly ChatMessage System_ = new(ChatRole.System, "sys");

    // Each of these is estimated at 29 tokens: 100 ASCII characters / 4, plus 4.
    private static ChatMessage User(char c) => new(ChatRole.User, new string(c, 100));
    private static ChatMessage Bot(char c) => new(ChatRole.Assistant, new string(c, 100));

    private static List<ChatMessage> Conversation() => [System_, User('a'), Bot('b'), User('c'), Bot('d'), User('e')];

    private static Func<string?, IReadOnlyList<ChatMessage>, Task<string>> Returns(string summary) =>
        (_, _) => Task.FromResult(summary);

    [Theory]
    [InlineData("", 0)]
    [InlineData("abcd", 1)]
    [InlineData("abcde", 2)]
    [InlineData("مرحبا", 3)]
    public void Estimate_counts_non_ascii_as_more_expensive(string text, int tokens) =>
        Assert.Equal(tokens, HistoryTrimmer.Estimate(text));

    [Fact]
    public async Task Under_budget_nothing_changes_and_no_summary_is_requested()
    {
        var result = await HistoryTrimmer.FitAsync(Conversation(), 1000, 40,
            (_, _) => throw new InvalidOperationException("should not be called"));

        Assert.Equal(Conversation().Select(m => m.Text), result.Messages.Select(m => m.Text));
        Assert.Equal(0, result.DroppedMessages);
    }

    [Fact]
    public async Task Oldest_turn_is_dropped_whole_and_summarized()
    {
        var history = Conversation();
        IReadOnlyList<ChatMessage>? seen = null;

        var result = await HistoryTrimmer.FitAsync(history, 140, 40, (_, dropped) =>
        {
            seen = dropped;
            return Task.FromResult("short");
        });

        Assert.Equal([history[1], history[2]], seen);
        Assert.Equal([System_.Text, "Earlier conversation: short", history[3].Text, history[4].Text, history[5].Text],
            result.Messages.Select(m => m.Text));
        Assert.True(result.Summarized);
        Assert.True(HistoryTrimmer.Estimate(result.Messages) <= 140);
        Assert.Equal(6, history.Count); // the input list is not changed
    }

    [Fact]
    public async Task The_newest_turn_is_never_dropped()
    {
        var result = await HistoryTrimmer.FitAsync(Conversation(), 70, 20, Returns("s"));

        Assert.Equal(4, result.DroppedMessages);
        Assert.Equal(new string('e', 100), result.Messages[^1].Text);
    }

    [Fact]
    public async Task A_single_oversized_message_is_kept_as_it_is()
    {
        var result = await HistoryTrimmer.FitAsync([System_, User('a')], 10, 5, Returns("s"));

        Assert.Equal(2, result.Messages.Count);
        Assert.Equal(0, result.DroppedMessages);
    }

    [Fact]
    public async Task A_previous_summary_is_folded_into_the_new_one()
    {
        List<ChatMessage> history = Conversation();
        history.Insert(1, new(ChatRole.System, "Earlier conversation: old facts"));
        string? previous = null;

        var result = await HistoryTrimmer.FitAsync(history, 140, 40, (old, _) =>
        {
            previous = old;
            return Task.FromResult("new");
        });

        Assert.Equal("old facts", previous);
        Assert.Single(result.Messages, m => m.Text.StartsWith(HistoryTrimmer.SummaryPrefix));
        Assert.Equal("Earlier conversation: new", result.Messages[1].Text);
    }

    [Fact]
    public async Task A_summary_that_is_too_long_is_cut()
    {
        var result = await HistoryTrimmer.FitAsync(Conversation(), 140, 40, Returns(new string('x', 2000)));

        Assert.True(HistoryTrimmer.Estimate([result.Messages[1]]) <= 40);
        Assert.True(HistoryTrimmer.Estimate(result.Messages) <= 140);
    }

    [Fact]
    public async Task An_empty_summary_means_the_turns_are_only_dropped()
    {
        var result = await HistoryTrimmer.FitAsync(Conversation(), 140, 40, Returns("  "));

        Assert.False(result.Summarized);
        Assert.Equal(4, result.Messages.Count);
    }
}
