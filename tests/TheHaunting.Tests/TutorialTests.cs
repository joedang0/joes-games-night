using System.Text.Json;
using TheHaunting.Game;

namespace TheHaunting.Tests;

public class TutorialTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_practice_round_always_shows_every_step_and_one_death(bool everyoneTakesPart)
    {
        for (var seed = 0; seed < 400; seed++)
        {
            var engine = Bots.NewEngine(4 + seed % 7, seed);
            var bots = new Bots(engine, new Random(seed));
            Assert.Null(engine.StartTutorial());
            var phases = new List<Phase>();
            while (engine.State.Phase != Phase.TutorialEnd)
            {
                phases.Add(engine.State.Phase);
                Assert.True(phases.Count < 60, "The practice round never finished.");
                if (engine.State.Phase == Phase.Morning)
                {
                    Assert.Equal(1, engine.State.Players.Count(p => p.Fate == Fate.Murdered));
                    Assert.Equal(everyoneTakesPart, engine.Find(engine.State.VictimId)!.LastWords != null);
                }
                Assert.NotEmpty(engine.State.Script);
                if (everyoneTakesPart)
                {
                    bots.Act();
                }
                Assert.Null(engine.Next());
            }
            Assert.Equal(Bots.Content.Shared.Tutorial.Steps.Select(s => s.Phase).SkipLast(1), phases.Distinct());
            Assert.All(engine.State.Players, p => Assert.True(p.RoleIsPublic));
        }
    }

    [Fact]
    public void The_practice_round_leaves_no_trace_on_the_real_game()
    {
        var history = new GameHistory();
        var before = JsonSerializer.Serialize(history);
        var engine = Bots.NewEngine(9, 1, history);
        engine.State.EpisodeChoice = Bots.Content.Episodes[0].Id;
        var tokens = engine.State.Players.Select(p => p.Token).ToList();
        Assert.Null(engine.StartTutorial());
        new Bots(engine, new Random(1)).PlayUntil(() => engine.State.Phase == Phase.TutorialEnd);
        Assert.NotNull(engine.Next());
        engine.NewGame();

        Assert.Equal(before, JsonSerializer.Serialize(history));
        Assert.Equal(Phase.Lobby, engine.State.Phase);
        Assert.False(engine.State.IsTutorial);
        Assert.Equal(Bots.Content.Episodes[0].Id, engine.State.EpisodeChoice);
        Assert.Equal(tokens, engine.State.Players.Select(p => p.Token));
        Assert.All(engine.State.Players, p => Assert.True(p.Alive && p.Notes.Count == 0 && p.CallsReceived == 0 && !p.RoleIsPublic));
        Assert.Null(engine.Next());
        Assert.Equal(Phase.Roles, engine.State.Phase);
    }

    [Fact]
    public void The_practice_round_needs_four_players_and_only_starts_from_the_lobby()
    {
        Assert.NotNull(Bots.NewEngine(3, 1).StartTutorial());
        var engine = Bots.NewEngine(9, 1);
        Assert.Null(engine.Next());
        Assert.NotNull(engine.StartTutorial());
        Assert.False(engine.State.IsTutorial);
    }

    [Fact]
    public void A_phone_can_ring_in_the_practice_debate_without_promises_about_tonight()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            var engine = Bots.NewEngine(10, seed);
            Assert.Null(engine.StartTutorial());
            new Bots(engine, new Random(seed)).PlayUntil(() => engine.State.Phase == Phase.Debate);
            Assert.Null(engine.RingPhone());
            Assert.Contains(engine.State.Call!.Kind, new[] { CallKind.Tip, CallKind.Bluff });
        }
    }
}
