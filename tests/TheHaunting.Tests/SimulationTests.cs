using System.Text.Json;
using TheHaunting.Game;
using Xunit.Abstractions;

namespace TheHaunting.Tests;

public class SimulationTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    public void Neither_side_dominates(int players)
    {
        const int games = 1000;
        var results = new List<(int Murderers, bool Won, int Round)>();
        for (var seed = 0; seed < games; seed++)
        {
            var engine = Bots.NewEngine(players, seed);
            engine.Next();
            var murderers = engine.Living.Count(p => p.Role == Role.Murderer);
            new Bots(engine, new Random(seed)).PlayToEnd();
            results.Add((murderers, engine.State.Winner == Role.Contestant, engine.State.Round));
        }
        var rate = results.Average(r => r.Won ? 1.0 : 0);
        var byCount = results.GroupBy(r => r.Murderers).OrderBy(g => g.Key).Select(g => $"{g.Key}: {g.Average(r => r.Won ? 1.0 : 0):P0}");
        output.WriteLine($"{players} players: contestants win {rate:P0} ({string.Join(", ", byCount)}), {results.Average(r => r.Round):F1} rounds");
        Assert.InRange(rate, 0.3, 0.7);
    }

    [Fact]
    public void Stories_do_not_repeat_while_unused_lines_remain()
    {
        var history = new GameHistory();
        var used = new List<string>();
        for (var game = 0; game < 3; game++)
        {
            var engine = Bots.NewEngine(10, game, history, "broadcast");
            new Bots(engine, new Random(game)).PlayToEnd();
            used.AddRange(engine.State.Used);
        }
        foreach (var (kind, available) in new[] { (":event:", 8), (":death:", 20), (":opening:", 3), ("challenge:", 9), ("face:", 14), ("drawing:", 24), ("likely:", 30) })
        {
            var keys = used.Where(k => k.Contains(kind)).ToList();
            Assert.Equal(Math.Min(keys.Count, available), keys.Distinct().Count());
        }
    }

    /// <summary>A twist should change how a story feels, not who usually wins it.</summary>
    [Theory]
    [InlineData("broadcast")]
    [InlineData("harvest")]
    [InlineData("voyage")]
    [InlineData("retreat")]
    public void Every_story_is_fair(string story)
    {
        var wins = Enumerable.Range(0, 800).Count(seed =>
        {
            var engine = Bots.NewEngine(7 + seed % 4, seed, story: story);
            new Bots(engine, new Random(seed)).PlayToEnd();
            return engine.State.Winner == Role.Contestant;
        });
        output.WriteLine($"{story}: contestants win {wins / 800.0:P0}");
        Assert.InRange(wins / 800.0, 0.3, 0.7);
    }

    [Fact]
    public void Four_games_in_a_row_tell_four_stories()
    {
        var history = new GameHistory();
        var stories = Enumerable.Range(0, 4).Select(seed =>
        {
            var engine = Bots.NewEngine(8, seed, history);
            new Bots(engine, new Random(seed)).PlayToEnd();
            return engine.State.EpisodeId;
        });
        Assert.Equal(4, stories.Distinct().Count());
    }

    [Fact]
    public void Every_script_placeholder_is_filled()
    {
        var history = new GameHistory();
        for (var seed = 0; seed < 200; seed++)
        {
            var engine = Bots.NewEngine(7 + seed % 4, seed, history, Bots.Content.Episodes[seed / 4 % 4].Id);
            var bots = new Bots(engine, new Random(seed));
            while (engine.State.Phase != Phase.Awards)
            {
                bots.Act();
                engine.Next();
                Assert.All(engine.State.Script, line => Assert.DoesNotContain("{", line));
                Assert.DoesNotContain("{", engine.State.Call?.Text ?? "");
                Assert.All(engine.State.Players.SelectMany(p => p.Notes), note => Assert.DoesNotContain("{", note.Text));
            }
        }
    }

    [Fact]
    public void A_saved_game_can_be_restored_and_finished_from_any_phase()
    {
        foreach (var phase in Enum.GetValues<Phase>().Except([Phase.Lobby, Phase.Credits, Phase.Awards, Phase.TutorialEnd]))
        {
            var engine = Bots.NewEngine(9, 5, story: phase is Phase.Sharing or Phase.SharingResult ? "retreat" : null);
            var bots = new Bots(engine, new Random(5));
            bots.PlayUntil(() => engine.State.Phase == phase || engine.State.Phase == Phase.Credits);
            bots.Act();
            var saved = JsonSerializer.Serialize(engine.State, GameService.Json);
            var restored = new GameEngine(Bots.Content, new GameHistory(), new Random(6))
            {
                State = JsonSerializer.Deserialize<GameState>(saved, GameService.Json)!
            };
            Assert.Equal(saved, JsonSerializer.Serialize(restored.State, GameService.Json));
            new Bots(restored, new Random(6)).PlayToEnd();
        }
    }

    [Fact]
    public void Every_episode_has_enough_content()
    {
        Assert.All(Bots.Content.Episodes, episode =>
        {
            Assert.True(episode.Cast.Count >= GameEngine.MaxPlayers);
            Assert.True(episode.Deaths.Distinct().Count() >= 20);
            Assert.True(episode.Events.Count >= 8);
            Assert.Equal(Bots.Content.Episodes[0].Words.Keys.Order(), episode.Words.Keys.Order());
            Assert.Equal(Bots.Content.Episodes[0].Events.Select(e => e.Effect).Order(), episode.Events.Select(e => e.Effect).Order());
            Assert.True(episode.Twist == null || GameEngine.Twists.Contains(episode.Twist.Id));
            Assert.All(Enum.GetNames<CallKind>(), kind => Assert.NotEmpty(episode.Calls[kind.ToLowerInvariant()]));
            Assert.All(new[] { "contestantsEasy", "contestants", "murderersFlawless", "murderers" }, e => Assert.NotEmpty(episode.Endings[e]));
        });
        Assert.True(Bots.Content.Shared.Pictures.Distinct().Count() > 12);
    }
}
