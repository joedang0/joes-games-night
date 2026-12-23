using TheHaunting.Game;

namespace TheHaunting.Tests;

public class TwistTests
{
    private static GameEngine At(string story, Func<GameEngine, bool> wanted, int players = 9)
    {
        for (var seed = 1; seed < 500; seed++)
        {
            var engine = Bots.NewEngine(players, seed, story: story);
            new Bots(engine, new Random(seed)).PlayUntil(() => wanted(engine) || engine.State.Phase == Phase.Credits);
            if (wanted(engine))
            {
                return engine;
            }
        }
        throw new InvalidOperationException("No game reached that point.");
    }

    [Fact]
    public void The_crown_counts_twice_and_moves_on_each_day()
    {
        var engine = At("harvest", e => e.State.Phase == Phase.Vote);
        var wearer = engine.Find(engine.State.CrownedId)!;
        var target = engine.VoteOptions(wearer).First();
        Assert.Null(engine.SubmitVote(wearer, target.Id));
        engine.Next();
        Assert.Equal(2, engine.State.RevealOrder.Count(v => v.VoterId == wearer.Id && v.TargetId == target.Id));
        while (engine.State.Phase == Phase.VoteReveal)
        {
            engine.Next();
        }
        Assert.Equal(target.Id, engine.State.BanishedId);
        Assert.Single(engine.State.Ballots);

        var later = At("harvest", e => e.State is { Phase: Phase.Debate, Round: 2, IsFinale: false });
        Assert.Equal(2, later.State.Players.Count(p => p.CrownsWorn == 1));
        Assert.Null(At("harvest", e => e.State.IsFinale).State.CrownedId);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    public void Nobody_sleeps_alone(int players)
    {
        var engine = At("voyage", e => e.State.Phase == Phase.Opening, players);
        Assert.All(engine.State.Players.GroupBy(p => p.Cabin), cabin => Assert.InRange(cabin.Count(), 2, 3));
        Assert.All(engine.State.Players, p => Assert.Equal($"Cabin {p.Cabin}", engine.BadgeOf(p)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_murdered_cabin_mate_leaves_a_true_note_unless_a_murderer_finds_it(bool mateIsMurderer)
    {
        var engine = At("voyage", e => e.State is { Phase: Phase.Morning, TwistNews: not null }
            && e.Living.Any(p => p.Cabin == e.Find(e.State.VictimId)!.Cabin && p.Role == Role.Murderer == mateIsMurderer));
        var victim = engine.Find(engine.State.VictimId)!;
        var mate = engine.Living.First(p => p.Cabin == victim.Cabin && p.Role == Role.Murderer == mateIsMurderer);
        var note = mate.Notes.Last(n => n.Text.Contains(victim.Name)).Text;
        Assert.Equal(mateIsMurderer, note.Contains("destroyed"));
        Assert.Equal(!mateIsMurderer, note.Contains("it's true"));
    }

    [Fact]
    public void The_circle_names_exactly_one_author_and_only_at_the_end()
    {
        var engine = At("retreat", e => e.State.Phase == Phase.Sharing);
        var writer = engine.Living.First();
        Assert.NotNull(engine.SubmitShare(writer, "   "));
        Assert.NotNull(engine.SubmitShare(writer, new string('x', 121)));
        Assert.Null(engine.SubmitShare(writer, "First thought"));
        Assert.Null(engine.SubmitShare(writer, " Second   thought "));
        Assert.Null(engine.SubmitShare(engine.Living.Last(), "Something else"));
        engine.Next();
        Assert.Equal(["Second thought", "Something else"], engine.State.Shares.Select(s => s.Text).Order());
        Assert.Null(engine.State.NamedShareId);
        var step = engine.Step;
        engine.Next();
        Assert.NotNull(engine.State.NamedShareId);
        Assert.NotEqual(step, engine.Step);
        engine.Next();
        Assert.Equal(Phase.Challenge, engine.State.Phase);
    }

    [Fact]
    public void The_host_can_take_down_anything_written_in_the_circle()
    {
        var engine = At("retreat", e => e.State.Phase == Phase.Sharing);
        Assert.Null(engine.SubmitShare(engine.Living.First(), "Too far"));
        engine.Next();
        engine.Next();
        engine.RemoveShare(engine.State.NamedShareId!);
        var tv = System.Text.Json.JsonSerializer.Serialize(new ViewBuilder(engine).Tv(), GameService.Json);
        Assert.DoesNotContain("Too far", tv);
        engine.Next();
        Assert.Equal(Phase.Challenge, engine.State.Phase);
    }

    [Fact]
    public void Names_can_be_corrected_in_the_lobby_only()
    {
        var engine = Bots.NewEngine(7, 1);
        var player = engine.State.Players[0];
        Assert.NotNull(engine.Rename(player, engine.State.Players[1].Name));
        Assert.NotNull(engine.Rename(player, " "));
        Assert.Null(engine.Rename(player, " Josephine "));
        Assert.Equal("Josephine", player.Name);
        engine.Next();
        Assert.NotNull(engine.Rename(player, "Someone"));
    }

    [Fact]
    public void An_empty_circle_goes_straight_to_the_challenge()
    {
        var engine = At("retreat", e => e.State.Phase == Phase.Sharing);
        engine.Next();
        Assert.Equal(Phase.Challenge, engine.State.Phase);
    }
}
