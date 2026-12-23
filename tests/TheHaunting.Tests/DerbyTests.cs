using System.Collections.Concurrent;
using System.Text.Json;
using TheHaunting.Derby;
using TheHaunting.Game;
using Xunit.Abstractions;

namespace TheHaunting.Tests;

public class DerbyTests(ITestOutputHelper output)
{
    private DateTime time = new(2026, 1, 1, 20, 0, 0, DateTimeKind.Utc);
    private readonly List<Player> players = [];

    private DerbyEngine Start(int count, int seed = 1)
    {
        players.AddRange(Enumerable.Range(1, count).Select(i => new Player { Name = "Player " + i }));
        return DerbyEngine.Start(() => players, new Random(seed), () => time);
    }

    private static void GoTo(DerbyEngine derby, DerbyPhase phase)
    {
        for (var i = 0; i < 4 && derby.State.Phase != phase; i++)
        {
            derby.Next();
        }
        Assert.Equal(phase, derby.State.Phase);
    }

    private static string Text(object? view) => JsonSerializer.Serialize(view, GameService.Json);

    /// <summary>Runs a lot of races on several cores at once.</summary>
    private static List<Race> ManyRaces(int runners, int races)
    {
        const int series = 4;
        var finished = new ConcurrentBag<Race>();
        Parallel.For(0, series, new ParallelOptions { MaxDegreeOfParallelism = series }, seed =>
        {
            var riders = Enumerable.Range(1, runners).Select(i => new Player { Name = "Player " + i }).ToList();
            var derby = DerbyEngine.Start(() => riders, new Random(seed));
            for (var i = 0; i < races / series; i++)
            {
                GoTo(derby, DerbyPhase.Result);
                finished.Add(derby.Race);
                GoTo(derby, DerbyPhase.LineUp);
            }
        });
        return finished.ToList();
    }

    [Theory]
    [InlineData(2, 6)]
    [InlineData(6, 6)]
    [InlineData(10, 10)]
    public void Everybody_rides_something_different(int count, int field)
    {
        var derby = Start(count);
        Assert.Equal(field, derby.Race.Runners.Count);
        Assert.Equal(count, derby.Race.Runners.Count(r => r.PlayerId != null));
        Assert.Equal(field, derby.Race.Runners.Select(r => r.MountId).Distinct().Count());
        Assert.Equal(field, derby.Race.Runners.Select(r => r.Form).Distinct().Count());
    }

    [Fact]
    public void Every_track_gets_a_turn_before_any_comes_round_again()
    {
        var derby = Start(7);
        var seen = new List<string>();
        for (var i = 0; i < Stable.Tracks.Length * 2; i++)
        {
            seen.Add(derby.Race.TrackId);
            Assert.Equal(i + 1, derby.Race.Number);
            Assert.Equal(0, derby.Race.Course[0].Start);
            Assert.Equal(RaceSimulator.Length, derby.Race.Course[^1].End);
            Assert.All(derby.Race.Course.Zip(derby.Race.Course.Skip(1)), p => Assert.Equal(p.First.End, p.Second.Start));
            GoTo(derby, DerbyPhase.Result);
            GoTo(derby, DerbyPhase.LineUp);
        }
        Assert.Equal(Stable.Tracks.Length, seen.Take(Stable.Tracks.Length).Distinct().Count());
        Assert.All(seen.Zip(seen.Skip(1)), p => Assert.NotEqual(p.First, p.Second));
    }

    [Fact]
    public void The_host_can_pick_a_track_until_the_race_starts()
    {
        var derby = Start(7);
        foreach (var track in Stable.Tracks)
        {
            Assert.Null(derby.ChooseTrack(track.Id));
            Assert.Equal(track.Id, derby.Race.TrackId);
            Assert.Equal(1, derby.Race.Number);
        }
        Assert.NotNull(derby.ChooseTrack("nowhere"));
        derby.Next();
        Assert.NotNull(derby.ChooseTrack(Stable.Tracks[0].Id));
    }

    [Fact]
    public void Races_are_close_and_the_right_length()
    {
        var races = ManyRaces(9, 200);
        var winning = races.Select(r => r.FinishTimes.Min()!.Value).ToList();
        int LeaderAt(Race race, int tick) => Enumerable.Range(0, 9).MaxBy(r => race.Tracks[r][tick]);
        var leadChanges = races.Average(r => Enumerable.Range(4, (int)(r.FinishTimes.Min()!.Value * 4) - 5).Count(t => LeaderAt(r, t) != LeaderAt(r, t + 1)));
        output.WriteLine($"winning time {winning.Min():0}-{winning.Max():0}s, {leadChanges:0.0} lead changes");
        Assert.InRange(winning.Min(), 40, 90);
        Assert.InRange(winning.Max(), 40, 90);
        Assert.InRange(leadChanges, 3, 30);
        Assert.All(races, race =>
        {
            Assert.Equal(9, race.Order.Distinct().Count());
            Assert.Equal(race.Runners[race.FinishTimes.IndexOf(race.FinishTimes.Min())].Id, race.Order[0]);
            Assert.Single(race.Tracks.Select(t => t.Count).Distinct());
            Assert.All(race.Tracks, t => Assert.True(t.Zip(t.Skip(1)).All(p => p.Second >= p.First)));
        });
    }

    [Fact]
    public void Every_race_is_full_of_mishaps()
    {
        Assert.All(ManyRaces(8, 120), race =>
        {
            // Now and then there's nobody for a surprise to happen to.
            Assert.InRange(race.Incidents.Select(i => i.Kind).Where(Stable.Surprises.Contains).Distinct().Count(), 3, 4);
            Assert.NotNull(race.Replay);
            Assert.InRange(race.Awards.Count, 2, 3);
            Assert.Equal(race.Awards.Count, race.Awards.Select(a => a.RunnerId).Distinct().Count());
            Assert.Equal(new Derby.Award(race.Order[^1], "The Wooden Spoon"), race.Awards[^1]);
        });
    }

    [Fact]
    public void Everyone_has_the_same_chance_whatever_they_ride()
    {
        var races = ManyRaces(8, 1600);
        var byMount = races.SelectMany(r => r.Runners.Select(x => (x.MountId, Won: r.Order[0] == x.Id))).GroupBy(x => x.MountId)
            .ToDictionary(g => g.Key, g => g.Average(x => x.Won ? 1.0 : 0));
        var byLane = Enumerable.Range(0, 8).Select(lane => races.Average(r => r.Order[0] == r.Runners[lane].Id ? 1.0 : 0)).ToList();
        output.WriteLine(string.Join(", ", byMount.Select(m => $"{m.Key} {m.Value:P0}")) + " | lanes " + string.Join(", ", byLane.Select(l => l.ToString("P0"))));
        Assert.All(byMount.Values.Concat(byLane), share => Assert.InRange(share, 0.08, 0.17));
    }

    [Fact]
    public void The_race_runs_itself_and_can_be_paused()
    {
        var derby = Start(8, 2);
        time = time.AddMinutes(5);
        Assert.False(derby.Tick());
        derby.Next();
        time = time.AddSeconds(5);
        Assert.False(derby.Tick());
        derby.TogglePause();
        time = time.AddMinutes(10);
        Assert.False(derby.Tick());
        Assert.False(derby.CanReleaseGeese);
        derby.TogglePause();
        time = time.AddSeconds(120);
        Assert.True(derby.Tick());
        Assert.Equal(DerbyPhase.Result, derby.State.Phase);
        Assert.False(derby.Tick());
    }

    [Theory]
    [InlineData(8)]
    [InlineData(30)]
    [InlineData(45)]
    public void The_geese_change_the_future_but_not_the_past(int secondsIn)
    {
        for (var seed = 0; seed < 12; seed++)
        {
            players.Clear();
            var derby = Start(8, seed);
            Assert.False(derby.CanReleaseGeese);
            derby.Next();
            time = time.AddSeconds(secondsIn);
            var seen = (int)(derby.RaceTime() / RaceSimulator.TickSeconds) + 1;
            var before = derby.Race.Tracks.Select(t => t.Take(seen).ToList()).ToList();
            Assert.Null(derby.ReleaseGeese());
            Assert.Equal(before, derby.Race.Tracks.Select(t => t.Take(seen).ToList()));
            Assert.NotNull(derby.ReleaseGeese());
            Assert.InRange(derby.Race.Incidents.Count(i => i.Kind == "geese"), 1, 3);
            Assert.Equal(8, derby.Race.Order.Distinct().Count());
        }
    }

    [Fact]
    public void Only_the_TV_knows_what_happens_before_the_finish()
    {
        var derby = Start(6, 8);
        var views = new DerbyViews(derby);
        foreach (var phase in new[] { DerbyPhase.LineUp, DerbyPhase.Race })
        {
            GoTo(derby, phase);
            foreach (var view in new[] { views.Tv(), views.ForPlayer(players[0]), views.ForHost(new HashSet<string>(), true) })
            {
                Assert.Null(view["order"]);
                Assert.Null(view["awards"]);
            }
            Assert.DoesNotContain("incidents", Text(views.ForPlayer(players[0])) + Text(views.ForHost(new HashSet<string>(), true)));
        }
        GoTo(derby, DerbyPhase.Result);
        Assert.NotNull(views.ForPlayer(players[0])["order"]);
    }

    [Fact]
    public void Riders_keep_what_they_choose_until_they_change_it()
    {
        var derby = Start(9);
        var look = new Look("snail", "pan", "worm");
        Assert.Null(derby.ChooseLook(players[4], look));
        Assert.Null(derby.ChooseLook(players[5], look));
        for (var race = 0; race < 3; race++)
        {
            var runner = derby.Race.Runners.Single(r => r.PlayerId == players[4].Id);
            Assert.Equal(look, new Look(runner.MountId, runner.Hat, runner.Dance));
            Assert.NotNull(derby.ChooseLook(players[4], look with { Hat = "nonsense" }));
            derby.Next();
            Assert.NotNull(derby.ChooseLook(players[4], look with { Hat = "duck" }));
            GoTo(derby, DerbyPhase.Result);
            GoTo(derby, DerbyPhase.LineUp);
        }
        // Everybody else gets something nobody picked, for as long as there's enough to go round.
        var others = derby.Race.Runners.Where(r => r.PlayerId != players[4].Id && r.PlayerId != players[5].Id).Select(r => r.MountId).ToList();
        Assert.DoesNotContain("snail", others);
        Assert.Equal(others.Count, others.Distinct().Count());
    }

    [Fact]
    public void Latecomers_leavers_and_saved_games_all_survive()
    {
        var derby = Start(7, 9);
        GoTo(derby, DerbyPhase.Race);
        players.Add(new Player { Name = "Late" });
        players.RemoveAt(0);
        var saved = Text(derby.State);
        var restored = new DerbyEngine(JsonSerializer.Deserialize<DerbyState>(saved, GameService.Json)!, () => players, new Random(1), () => time);
        Assert.Equal(saved, Text(restored.State));
        GoTo(restored, DerbyPhase.Result);
        var views = new DerbyViews(restored);
        Assert.NotEmpty(Text(views.Tv()) + Text(views.ForHost(new HashSet<string>(), true)) + Text(views.ForPlayer(players[^1])));
        GoTo(restored, DerbyPhase.LineUp);
        Assert.Contains(restored.Race.Runners, r => r.Name == "Late");
        Assert.DoesNotContain(restored.Race.Runners, r => r.Name == "Player 1");
    }

    [Fact]
    public void A_practice_race_leads_into_the_real_ones()
    {
        players.AddRange(Enumerable.Range(1, 3).Select(i => new Player { Name = "Player " + i }));
        var derby = DerbyEngine.StartPractice(() => players, new Random(1), () => time);
        Assert.Equal(("pier", 0), (derby.Race.TrackId, derby.Race.Number));
        foreach (var phase in Enum.GetValues<DerbyPhase>())
        {
            Assert.Equal(phase, derby.State.Phase);
            Assert.NotNull(new DerbyViews(derby).Tv()["tutorial"]);
            derby.Next();
        }
        Assert.Equal((DerbyPhase.LineUp, 1), (derby.State.Phase, derby.Race.Number));
        Assert.Null(new DerbyViews(derby).Tv()["tutorial"]);
        Assert.NotEqual("pier", derby.Race.TrackId);
    }
}
