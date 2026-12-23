using TheHaunting.Game;

namespace TheHaunting.Tests;

public class SuspenseTests
{
    private static List<CastVote> Votes(string targets) => targets.Select((t, i) => new CastVote("voter" + i, t.ToString())).ToList();

    private static string Reveal(string targets) => string.Concat(Suspense.Order(Votes(targets)).Select(v => v.TargetId));

    [Theory]
    [InlineData("AAAABBB", 6)]
    [InlineData("AAAAABBBC", 8)]
    [InlineData("AAAABBBB", 7)]
    [InlineData("AAAAAAAB", 5)]
    [InlineData("AAAAAAA", 3)]
    [InlineData("A", 0)]
    [InlineData("", 0)]
    public void The_host_is_left_with_the_deciding_vote(string targets, int shownFirst)
    {
        var order = Suspense.Order(Votes(targets));
        Assert.Equal(shownFirst, Suspense.VotesBeforeDecision(order));
    }

    [Fact]
    public void Every_vote_is_revealed_exactly_once()
    {
        var votes = Votes("ABACABAAC");
        var order = Suspense.Order(votes);
        Assert.Equal(votes.OrderBy(v => v.VoterId), order.OrderBy(v => v.VoterId));
    }

    [Fact]
    public void Front_runners_stay_level_until_only_the_surplus_is_left()
    {
        var order = Reveal("AAAAABBB");
        Assert.Equal("AA", order[^2..]);
        for (var i = 2; i <= 6; i += 2)
        {
            Assert.Equal(order[..i].Count(c => c == 'A'), order[..i].Count(c => c == 'B'));
        }
    }
}
