using TheHaunting.Game;
using TheHaunting.Museum;

namespace TheHaunting.Tests;

public class PretendPlayerTests
{
    private static List<Player> Join(GameEngine engine, int count)
    {
        engine.State.Players.Clear();
        engine.State.Players.AddRange(Enumerable.Range(1, count).Select(i => new Player { Name = "Real " + i }));
        return engine.State.Players.ToList();
    }

    [Fact]
    public void A_big_and_simple_screen_is_kept_for_the_next_game()
    {
        var engine = Bots.NewEngine(8, 1);
        engine.State.Players[2].IsSimple = true;
        engine.NewGame();
        Assert.Equal([false, false, true, false, false, false, false, false], engine.State.Players.Select(p => p.IsSimple));
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(2, 5)]
    [InlineData(4, 4)]
    [InlineData(8, 8)]
    public void They_only_fill_in_when_there_are_too_few(int real, int expected)
    {
        var engine = Bots.NewEngine(4, 1);
        Join(engine, real);
        PretendPlayers.FillSeats(engine.State, GameEngine.MinTutorialPlayers);
        Assert.Equal(expected, engine.State.Players.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void A_practice_round_plays_itself_and_leaves_nobody_made_up_behind(int real)
    {
        for (var seed = 0; seed < 60; seed++)
        {
            var engine = Bots.NewEngine(4, seed);
            var people = Join(engine, real);
            var pretend = new PretendPlayers(new Random(seed));
            PretendPlayers.FillSeats(engine.State, GameEngine.MinTutorialPlayers);
            Assert.Null(engine.StartTutorial());
            for (var step = 0; step < 60 && engine.State.Phase != Phase.TutorialEnd; step++)
            {
                for (var i = 0; i < 200; i++)
                {
                    pretend.Act(engine, null, null);
                }
                var madeUp = engine.State.Players.Where(p => p.IsPretend).ToList();
                if (engine.State.Phase == Phase.Vote && engine.State.TiedIds.Count == 0)
                {
                    Assert.All(madeUp, p => Assert.NotNull(p.VoteId));
                }
                if (engine.State.Phase == Phase.Ghosts)
                {
                    Assert.All(madeUp, p => Assert.True(p.Alive ? p.LastWords != null : p.Message != null));
                }
                Assert.Null(engine.Next());
            }
            Assert.Equal(Phase.TutorialEnd, engine.State.Phase);
            engine.NewGame();
            Assert.Equal(people.Select(p => p.Id), engine.State.Players.Select(p => p.Id));
        }
    }

    [Fact]
    public void A_practice_exhibit_plays_itself()
    {
        var engine = Bots.NewEngine(4, 1);
        Join(engine, 0);
        PretendPlayers.FillSeats(engine.State, MuseumEngine.MinPlayersForDoubleAct);
        var seen = new HashSet<MuseumPhase>();
        var pretend = new PretendPlayers(new Random(1));
        var museum = MuseumEngine.Start(() => engine.State.Players, new GameHistory(), new Random(1), isPractice: true);
        for (var step = 0; step < 60 && museum.State.Phase != MuseumPhase.PracticeOver; step++)
        {
            for (var i = 0; i < 200; i++)
            {
                pretend.Act(engine, museum, null);
            }
            if (museum.State.Phase == MuseumPhase.Writing)
            {
                Assert.All(engine.State.Players, p => Assert.True(museum.HasFinishedWriting(p.Id)));
            }
            if (museum.State.Phase == MuseumPhase.Guess)
            {
                Assert.Equal(engine.State.Players.Count - 1, museum.Current!.Guesses.Count);
            }
            seen.Add(museum.State.Phase);
            Assert.Null(museum.Next());
        }
        Assert.Superset(new HashSet<MuseumPhase> { MuseumPhase.Sketch, MuseumPhase.Duel, MuseumPhase.Value, MuseumPhase.Paint, MuseumPhase.Describe, MuseumPhase.Repaint, MuseumPhase.Unveil, MuseumPhase.WorstVote, MuseumPhase.Worst, MuseumPhase.Heist, MuseumPhase.HeistReveal }, seen);
        Assert.Equal(MuseumPhase.PracticeOver, museum.State.Phase);
    }
}
