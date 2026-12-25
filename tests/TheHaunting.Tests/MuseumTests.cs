using System.Text.Json;
using TheHaunting.Game;
using TheHaunting.Museum;

namespace TheHaunting.Tests;

public class MuseumTests
{
    private DateTime time = new(2026, 1, 1, 20, 0, 0, DateTimeKind.Utc);
    private readonly List<Player> players = [];
    private readonly GameHistory history = new();

    private MuseumEngine Start(int count, int seed = 1)
    {
        players.AddRange(Enumerable.Range(1, count).Select(i => new Player { Name = "Player " + i }));
        return MuseumEngine.Start(() => players, history, new Random(seed), () => time);
    }

    private static readonly List<List<int>> Doodle = [[100, 100, 500, 500]];

    private static void Write(MuseumEngine museum, Player player, string? text = null)
    {
        foreach (var task in museum.TasksFor(player.Id).ToList())
        {
            Assert.Null(task.IsDrawing ? museum.SubmitDrawing(player, task.Id, Doodle) : museum.SubmitText(player, task.Id, text ?? $"{player.Name} on {task.Name}"));
        }
    }

    private void WriteAll(MuseumEngine museum) => players.ForEach(p => Write(museum, p));

    private static Answer Truth(Exhibit exhibit) => exhibit.Answers.Single(a => a.IsTrue);

    private MuseumEngine AtFirstGuess(int count)
    {
        var museum = Start(count);
        museum.Next();
        WriteAll(museum);
        museum.Next();
        ToGuess(museum);
        return museum;
    }

    /// <summary>Past any mystery, and past the performance.</summary>
    private static void ToGuess(MuseumEngine museum)
    {
        while (museum.Current!.IsMystery || museum.Current.IsSpecial)
        {
            museum.Skip();
        }
        Assert.Equal(MuseumPhase.Perform, museum.State.Phase);
        museum.Next();
        Assert.Equal(MuseumPhase.Guess, museum.State.Phase);
    }

    /// <summary>Everybody does their bit in a forgery, a double act or the heist.</summary>
    private void PlaySpecial(MuseumEngine museum)
    {
        for (var i = 0; i < players.Count; i++)
        {
            var player = players[i];
            var error = museum.State.Phase switch
            {
                MuseumPhase.Sketch => museum.SubmitDrawing(player, museum.Current!.Id, Doodle),
                MuseumPhase.Duel => museum.Choose(player, MuseumEngine.IsInPair(museum.Current!, player.Id) ? museum.Current!.PlayerId : i % 2 == 0 ? MuseumEngine.Match : MuseumEngine.Clash),
                MuseumPhase.Heist => museum.Rob(player, players[(i + 1) % players.Count].Id),
                // The further along the list, the further out.
                MuseumPhase.Value => museum.Appraise(player, player.Id == museum.Current!.PlayerId ? 20 : 21 + i),
                MuseumPhase.Paint or MuseumPhase.Repaint when museum.RestorationFor(player.Id) is { } work => museum.SubmitDrawing(player, work.Id, Doodle),
                MuseumPhase.Describe when museum.RestorationFor(player.Id) is { } work => museum.SubmitText(player, work.Id, "Described by " + player.Name),
                MuseumPhase.WorstVote when museum.CanJudge(player.Id) => museum.Guess(player, museum.State.Restorations.First(r => !MuseumEngine.HadAHandIn(r, player.Id)).Id),
                // One lucky player gets everything right.
                MuseumPhase.Guess when i == 0 && museum.CanGuess(player.Id) && museum.Current!.PlayerId != player.Id => museum.Guess(player, Truth(museum.Current).Id),
                _ => null
            };
            Assert.Null(error);
        }
    }

    /// <summary>Plays on until a round of this kind starts.</summary>
    private MuseumEngine At(MuseumPhase phase, int count)
    {
        var museum = Start(count);
        // Only one of the two in a small group, so make sure it's the one we want.
        history.Uses["museum-round:" + (phase == MuseumPhase.Duel ? "forgery" : "double")] = 1;
        for (var i = 0; i < 300 && museum.State.Phase != phase; i++)
        {
            if (museum.State.Phase == MuseumPhase.Writing)
            {
                WriteAll(museum);
            }
            PlaySpecial(museum);
            Assert.Null(museum.Next());
        }
        Assert.Equal(phase, museum.State.Phase);
        return museum;
    }

    private IEnumerable<Dictionary<string, object?>> ScreensExcept(MuseumEngine museum, params string[] ids) =>
        players.Where(p => !ids.Contains(p.Id)).Select(p => new MuseumViews(museum).ForPlayer(p)).Append(new MuseumViews(museum).Tv());

    [Fact]
    public void A_forgery_hides_who_drew_what_and_scores_like_an_exhibit()
    {
        var museum = At(MuseumPhase.Sketch, 5);
        var exhibit = museum.Current!;
        var star = players.Single(p => p.Id == exhibit.PlayerId);
        var others = players.Where(p => p != star).ToList();
        Assert.NotNull(museum.Next());
        museum.SubmitDrawing(others[0], exhibit.Id, [[123, 321, 400, 400]]);
        Assert.All(ScreensExcept(museum), v => Assert.DoesNotContain("123", Text(v["exhibit"])));
        Assert.Contains("123", Text(new MuseumViews(museum).ForHost(new HashSet<string>(), true)));
        // Taken down while drawing, so they get another go.
        Assert.Null(museum.Remove(exhibit.Drafts[others[0].Id].Id));
        Assert.Null(new MuseumViews(museum).ForPlayer(others[0])["sent"]);
        PlaySpecial(museum);
        Assert.NotNull(museum.SubmitDrawing(star, "nonsense", Doodle));
        Assert.Null(museum.Next());
        Assert.Equal(5, exhibit.Answers.Count);
        Assert.All(ScreensExcept(museum), v => Assert.DoesNotContain("\"isTrue\":true", Text(v)));
        Assert.False(museum.CanGuess(star.Id));
        var forgery = exhibit.Answers.Single(a => a.AuthorIds.Contains(others[0].Id));
        Assert.NotNull(museum.Guess(others[0], forgery.Id));
        museum.Guess(others[0], Truth(exhibit).Id);
        museum.Guess(others[1], forgery.Id);
        museum.Next();
        museum.Next();
        Assert.Equal(300, MuseumEngine.Points(exhibit)[others[0].Id]);
        Assert.Equal(100, MuseumEngine.Points(exhibit)[star.Id]);
    }

    [Fact]
    public void A_double_act_scores_for_agreeing_and_for_betting_right()
    {
        var museum = At(MuseumPhase.Duel, 5);
        var exhibit = museum.Current!;
        var pair = players.Where(p => MuseumEngine.IsInPair(exhibit, p.Id)).ToList();
        var others = players.Except(pair).ToList();
        Assert.Equal(2, pair.Count);
        Assert.NotNull(museum.Next());
        Assert.NotNull(museum.Choose(pair[0], MuseumEngine.Match));
        Assert.NotNull(museum.Choose(others[0], pair[0].Id));
        museum.Choose(pair[0], pair[0].Id);
        museum.Choose(pair[1], pair[0].Id);
        museum.Choose(others[0], MuseumEngine.Match);
        museum.Choose(others[1], MuseumEngine.Clash);
        void AssertHidden()
        {
            Assert.All(ScreensExcept(museum), v => Assert.Contains("\"isMatch\":null", Text(v["exhibit"])));
            Assert.All(ScreensExcept(museum), v => Assert.Contains("\"saidMatch\":null", Text(v["exhibit"])));
        }
        AssertHidden();
        Assert.All(ScreensExcept(museum), v => Assert.DoesNotContain($"\"choice\":\"{pair[0].Id}\"", Text(v["exhibit"])));
        Assert.Null(museum.Next());
        AssertHidden();
        time = time.AddSeconds(3);
        Assert.True(museum.Tick());
        AssertHidden();
        time = time.AddSeconds(5);
        Assert.True(museum.Tick());
        Assert.True(museum.IsRevealed);
        var points = MuseumEngine.Points(exhibit);
        Assert.Equal(3, points.Count);
        Assert.All([pair[0], pair[1], others[0]], p => Assert.Equal(200, points[p.Id]));
        exhibit.Choices[pair[1].Id] = pair[1].Id;
        Assert.Equal(200, Assert.Single(MuseumEngine.Points(exhibit), p => p.Key == others[1].Id).Value);
        Assert.Single(MuseumEngine.Points(exhibit));
    }

    [Fact]
    public void A_heist_only_pays_a_thief_who_is_alone()
    {
        var museum = At(MuseumPhase.Heist, 5);
        var before = museum.Standings();
        var (rich, poor) = (before[0], before[^1]);
        var rest = before.Skip(1).Take(3).Select(b => b.Player).ToList();
        Assert.NotNull(museum.Rob(rich.Player, rich.Player.Id));
        museum.Rob(poor.Player, rich.Player.Id);
        museum.Rob(rest[0], rest[1].Id);
        museum.Rob(rest[2], rest[1].Id);
        Assert.All(ScreensExcept(museum, poor.Player.Id), v => Assert.DoesNotContain("robberies", Text(v)));
        Assert.All(ScreensExcept(museum, players.Select(p => p.Id).ToArray()), v => Assert.False(v.ContainsKey("target")));
        museum.Next();
        Assert.DoesNotContain("thiefIds", Text(new MuseumViews(museum).Tv()));
        while (!museum.IsHeistOver)
        {
            time = time.AddSeconds(4);
            Assert.True(museum.Tick());
        }
        Assert.False(museum.Tick());
        var after = museum.Standings().ToDictionary(s => s.Player.Id, s => s.Score);
        var stolen = Math.Min(MuseumEngine.Loot, rich.Score);
        Assert.True(stolen > 0);
        Assert.Equal(rich.Score - stolen, after[rich.Player.Id]);
        Assert.Equal(poor.Score + stolen, after[poor.Player.Id]);
        Assert.All(rest, p => Assert.Equal(before.Single(b => b.Player == p).Score, after[p.Id]));
        Assert.All(after.Values, score => Assert.True(score >= 0));
        Assert.Null(museum.Next());
        Assert.Equal(MuseumPhase.Statues, museum.State.Phase);
    }

    [Fact]
    public void A_heist_can_be_skipped_or_ignored()
    {
        var museum = At(MuseumPhase.Heist, 4);
        museum.Rob(players[0], players[1].Id);
        Assert.Null(museum.Skip());
        Assert.Equal(MuseumPhase.Statues, museum.State.Phase);
        Assert.Empty(museum.State.Robberies);
        players.Clear();
        museum = At(MuseumPhase.Heist, 4);
        Assert.Null(museum.Next());
        Assert.Equal(MuseumPhase.Statues, museum.State.Phase);
    }

    [Fact]
    public void A_special_round_is_dropped_if_somebody_in_it_leaves()
    {
        var museum = At(MuseumPhase.Duel, 6);
        players.RemoveAll(p => p.Id == museum.Current!.PartnerId);
        Text(new MuseumViews(museum).Tv());
        Text(new MuseumViews(museum).ForHost(new HashSet<string>(), true));
        Assert.NotNull(museum.Next());
        Assert.Null(museum.Skip());
        Assert.NotEqual(MuseumPhase.Duel, museum.State.Phase);
    }

    [Fact]
    public void Small_groups_take_turns_between_the_special_rounds()
    {
        var museum = Start(6);
        var kinds = new List<bool>();
        for (var game = 0; game < 4; game++)
        {
            museum.State = new MuseumState();
            for (var i = 0; i < 200 && museum.State.Phase != MuseumPhase.Heist; i++)
            {
                if (museum.State.Phase == MuseumPhase.Writing)
                {
                    WriteAll(museum);
                }
                PlaySpecial(museum);
                Assert.Null(museum.Next());
            }
            Assert.Single(museum.State.Exhibits, e => e.IsValuation);
            kinds.Add(Assert.Single(museum.State.Exhibits, e => e.IsSpecial && !e.IsValuation).IsForgery);
        }
        Assert.NotEqual(kinds[0], kinds[1]);
        Assert.NotEqual(kinds[2], kinds[3]);
    }

    [Fact]
    public void The_nearest_guess_wins_a_valuation_and_the_numbers_stay_secret_until_the_end()
    {
        var museum = At(MuseumPhase.Value, 5);
        var exhibit = museum.Current!;
        var star = players.Single(p => p.Id == exhibit.PlayerId);
        var others = players.Where(p => p != star).ToList();
        Assert.Contains("hasn't sent the real number", museum.Next());
        Assert.Null(museum.Appraise(star, 4321));
        Assert.Contains("Nobody has guessed", museum.Next());
        Assert.NotNull(museum.Appraise(others[0], -1));
        Assert.NotNull(museum.Appraise(others[0], MuseumEngine.MaxAmount + 1));
        museum.Appraise(others[0], 4300);
        museum.Appraise(others[1], 4342);
        museum.Appraise(others[2], 9000);
        museum.Appraise(others[3], 1);
        Assert.All(ScreensExcept(museum, star.Id), v => Assert.DoesNotContain("4321", Text(v)));
        Assert.DoesNotContain("9000", Text(new MuseumViews(museum).Tv()));
        Assert.Null(museum.Next());
        for (var out_ = 0; out_ < 2; out_++)
        {
            Assert.All(ScreensExcept(museum), v => Assert.DoesNotContain("4321", Text(v)));
            time = time.AddSeconds(5);
            Assert.True(museum.Tick());
        }
        Assert.Equal([others[2].Id, others[3].Id], exhibit.RevealOrder.Take(2));
        Assert.DoesNotContain("4321", Text(new MuseumViews(museum).Tv()));
        time = time.AddSeconds(5);
        Assert.True(museum.Tick());
        Assert.True(museum.IsRevealed);
        Assert.Contains("4321", Text(new MuseumViews(museum).Tv()));
        // Two people were 21 out, one each way.
        Assert.Equal(new Dictionary<string, int> { [others[0].Id] = 100, [others[1].Id] = 100, [star.Id] = 50 }, MuseumEngine.Points(exhibit));
        exhibit.Amounts[others[1].Id] = 4321;
        Assert.Equal(new Dictionary<string, int> { [others[1].Id] = 200 }, MuseumEngine.Points(exhibit));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(10)]
    public void Every_restoration_passes_through_three_different_people(int count)
    {
        var museum = At(MuseumPhase.Paint, count);
        Assert.NotNull(museum.Next());
        PlaySpecial(museum);
        Assert.Null(museum.Next());
        // Whoever describes one mustn't be told what it was meant to be.
        Assert.All(players, p => Assert.DoesNotContain(museum.RestorationFor(p.Id)!.Text, Text(new MuseumViews(museum).ForPlayer(p))));
        PlaySpecial(museum);
        Assert.All(ScreensExcept(museum), v => Assert.DoesNotContain("Described by", Text(v)));
        museum.Next();
        Assert.All(players, p => Assert.Contains(museum.RestorationFor(p.Id)!.Description!.Text!, Text(new MuseumViews(museum).ForPlayer(p))));
        PlaySpecial(museum);
        Assert.Equal(count, museum.State.Restorations.Count);
        Assert.All(museum.State.Restorations, r => Assert.Equal(3, new[] { r.PlayerId, r.DescriberId, r.RepainterId }.Distinct().Count()));
        Assert.Equal(count, museum.State.Restorations.Select(r => r.DescriberId).Distinct().Count());
        Assert.Equal(count, museum.State.Restorations.Select(r => r.RepainterId).Distinct().Count());
        Assert.Null(museum.Next());
        for (var i = 0; i < count; i++)
        {
            Assert.Equal(MuseumPhase.Unveil, museum.State.Phase);
            Assert.DoesNotContain("Described by", Text(new MuseumViews(museum).Tv()));
            time = time.AddSeconds(6);
            Assert.True(museum.Tick());
            Assert.Contains("\"repainted\":null", Text(new MuseumViews(museum).Tv()));
            time = time.AddSeconds(6);
            Assert.True(museum.Tick());
            Assert.True(museum.IsRestorationShown);
            Assert.False(museum.Tick());
            museum.Next();
        }
        Assert.Equal(MuseumPhase.WorstVote, museum.State.Phase);
        var before = museum.Standings().ToDictionary(s => s.Player.Id, s => s.Score);
        var worst = museum.State.Restorations[0];
        Assert.NotNull(museum.Guess(players.Single(p => p.Id == worst.DescriberId), worst.Id));
        var voters = players.Where(p => p.Id != worst.DescriberId && p.Id != worst.RepainterId).ToList();
        voters.ForEach(p => Assert.Null(museum.Guess(p, worst.Id)));
        museum.Next();
        Assert.Equal(MuseumPhase.Worst, museum.State.Phase);
        Assert.Equal([worst], museum.WorstRestorations());
        foreach (var standing in museum.Standings())
        {
            var isGuilty = standing.Player.Id == worst.DescriberId || standing.Player.Id == worst.RepainterId;
            Assert.Equal(before[standing.Player.Id] + (isGuilty ? voters.Count * 50 : 0), standing.Score);
        }
        museum.Next();
        Assert.Equal((MuseumPhase.Writing, 2), (museum.State.Phase, museum.State.Half));
    }

    [Fact]
    public void Restorations_carry_on_when_people_leave_or_do_not_finish()
    {
        for (var seed = 0; seed < 30; seed++)
        {
            players.Clear();
            var museum = At(MuseumPhase.Paint, 6);
            void Hand(Player player)
            {
                if (museum.RestorationFor(player.Id) is { } work)
                {
                    Assert.Null(museum.State.Phase == MuseumPhase.Describe ? museum.SubmitText(player, work.Id, "A goose") : museum.SubmitDrawing(player, work.Id, Doodle));
                }
            }
            players.Skip(1).ToList().ForEach(Hand);
            museum.Next();
            Assert.Equal(5, museum.State.Restorations.Count);
            players.RemoveAt(2);
            players.Take(2).ToList().ForEach(Hand);
            museum.Next();
            Assert.All(museum.State.Restorations, r => Assert.NotEmpty(r.Description!.Text!));
            Assert.NotNull(museum.Next());
            players.Skip(1).ToList().ForEach(Hand);
            players.RemoveAt(1);
            Text(new MuseumViews(museum).ForHost(new HashSet<string>(), true));
            Assert.Null(museum.Next());
            for (var i = 0; i < 40 && museum.State.Phase != MuseumPhase.Writing; i++)
            {
                Text(new MuseumViews(museum).Tv());
                players.ForEach(p => Text(new MuseumViews(museum).ForPlayer(p)));
                PlaySpecial(museum);
                Assert.Null(museum.Next());
            }
            Assert.Equal((MuseumPhase.Writing, 2), (museum.State.Phase, museum.State.Half));
        }
    }

    [Fact]
    public void The_host_can_take_down_a_painting_or_skip_the_restoration()
    {
        var museum = At(MuseumPhase.Paint, 5);
        PlaySpecial(museum);
        var first = museum.State.Restorations[0];
        Assert.Contains(first.Original!.Id, Text(new MuseumViews(museum).ForHost(new HashSet<string>(), true)));
        Assert.Null(museum.Remove(first.Original.Id));
        Assert.Null(first.Original);
        PlaySpecial(museum);
        museum.Next();
        PlaySpecial(museum);
        // Too late to paint it again, so the whole thing goes.
        Assert.Null(museum.Remove(first.Original!.Id));
        Assert.Equal(4, museum.State.Restorations.Count);
        museum.Next();
        PlaySpecial(museum);
        museum.Next();
        Assert.NotNull(museum.Remove(museum.Unveiled!.Repainted!.Id));
        Assert.Null(museum.Remove(museum.State.Restorations[3].Repainted!.Id));
        Assert.Null(museum.Skip());
        Assert.Equal((MuseumPhase.Writing, 2), (museum.State.Phase, museum.State.Half));
        Assert.Empty(museum.RestorationPoints());
    }

    private MuseumEngine AtMystery(int count)
    {
        var museum = AtFirstGuess(count);
        while (!museum.Current!.IsMystery)
        {
            PlaySpecial(museum);
            Assert.Null(museum.Next());
        }
        Assert.Equal(MuseumPhase.Guess, museum.State.Phase);
        return museum;
    }

    [Fact]
    public void A_mystery_never_says_whose_it_is_until_the_end()
    {
        var museum = AtMystery(7);
        var exhibit = museum.Current!;
        var star = players.Single(p => p.Id == exhibit.PlayerId);
        Assert.DoesNotContain(star.Name + " ", exhibit.Text);
        Assert.NotNull(museum.Guess(star, exhibit.Answers.Single(a => a.SuspectId == star.Id).Id));
        foreach (var p in players)
        {
            Assert.Null(museum.Guess(p, exhibit.Answers.First(a => a.SuspectId != p.Id && (p != star || !a.IsTrue)).Id));
        }
        for (var i = 0; i < exhibit.Answers.Count + 1; i++)
        {
            foreach (var view in players.Where(p => p != star).Select(p => new MuseumViews(museum).ForPlayer(p)).Append(new MuseumViews(museum).Tv()))
            {
                using var json = JsonDocument.Parse(Text(view));
                var shown = json.RootElement.GetProperty("exhibit");
                Assert.Equal(JsonValueKind.Null, shown.GetProperty("playerId").ValueKind);
                Assert.Equal(JsonValueKind.Null, shown.GetProperty("name").ValueKind);
                Assert.DoesNotContain("\"isTrue\":true", Text(view));
                Assert.DoesNotContain("\"isYou\":true", Text(view));
            }
            // Everyone looks equally busy, the star included.
            Assert.All(players, p => Assert.True(museum.CanGuess(p.Id)));
            if (i == 0)
            {
                museum.Next();
            }
            else if (i < exhibit.Answers.Count)
            {
                time = time.AddSeconds(6);
                Assert.True(museum.Tick());
            }
        }
        time = time.AddSeconds(6);
        Assert.True(museum.Tick());
        Assert.Contains(star.Id, Text(((dynamic)new MuseumViews(museum).Tv()["exhibit"]!)));
    }

    [Fact]
    public void The_star_of_a_mystery_only_pretends_to_guess()
    {
        var museum = AtMystery(5);
        var exhibit = museum.Current!;
        var star = players.Single(p => p.Id == exhibit.PlayerId);
        museum.Guess(star, exhibit.Answers.First(a => !a.IsTrue).Id);
        var others = players.Where(p => p != star).ToList();
        others.ForEach(p => museum.Guess(p, Truth(exhibit).Id));
        // Everyone else was right, so the star's pretend guess mustn't earn them anything.
        Assert.False(MuseumEngine.Points(exhibit).ContainsKey(star.Id));
        Assert.Equal(100, MuseumEngine.Points(exhibit)[others[0].Id]);
        museum.Guess(others[0], exhibit.Answers.First(a => !a.IsTrue && a.SuspectId != others[0].Id).Id);
        Assert.Equal(150, MuseumEngine.Points(exhibit)[star.Id]);
    }

    private static string Text(object? view) => JsonSerializer.Serialize(view, GameService.Json);

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(10)]
    public void A_whole_game_works_and_gives_everyone_a_statue(int count)
    {
        var museum = Start(count);
        var random = new Random(count);
        var phases = new HashSet<MuseumPhase>();
        for (var i = 0; i < 400 && museum.State.Phase != MuseumPhase.Finish; i++)
        {
            if (museum.State.Phase == MuseumPhase.Writing)
            {
                // The stars of a special round have less to write, and so do the people who'd have faked them.
                Assert.All(players, p => Assert.InRange(museum.TasksFor(p.Id).Count(e => !e.IsMystery), 1, 3));
                Assert.Equal(count < 4 ? 0 : 1, players.Sum(p => museum.TasksFor(p.Id).Count(e => e.IsMystery)));
                WriteAll(museum);
            }
            PlaySpecial(museum);
            phases.Add(museum.State.Phase);
            if (museum.State.Phase == MuseumPhase.Guess)
            {
                var exhibit = museum.Current!;
                Assert.Equal(exhibit.IsMystery || exhibit.IsForgery ? count : exhibit.IsDrawing ? 3 : 4, exhibit.Answers.Count);
                Assert.Single(exhibit.Answers, a => a.IsTrue);
                foreach (var p in players.Where(p => museum.CanGuess(p.Id)))
                {
                    var options = exhibit.Answers.Where(a => a.SuspectId != p.Id && (a.IsTrue || !a.AuthorIds.Contains(p.Id))).ToList();
                    Assert.Null(museum.Guess(p, options[random.Next(options.Count)].Id));
                }
            }
            // Every view has to survive every step.
            Text(new MuseumViews(museum).Tv());
            Text(new MuseumViews(museum).ForHost(new HashSet<string>(), true));
            players.ForEach(p => Text(new MuseumViews(museum).ForPlayer(p)));
            Assert.Null(museum.Next());
        }
        Assert.Equal(MuseumPhase.Finish, museum.State.Phase);
        Assert.Contains(MuseumPhase.HeistReveal, phases);
        var special = museum.State.Exhibits.Where(e => e.IsSpecial && !e.IsValuation).ToList();
        Assert.True(Assert.Single(museum.State.Exhibits, e => e.IsValuation).IsFinished);
        Assert.Equal(count >= 4, phases.Contains(MuseumPhase.Worst));
        // Nobody gets more than one turn in the spotlight.
        var chosen = museum.State.Exhibits.Where(e => e.IsSpecial).SelectMany(e => new[] { e.PlayerId, e.PartnerId }).OfType<string>().ToList();
        Assert.Equal(chosen.Count, chosen.Distinct().Count());
        Assert.Equal(count < 8 ? 1 : 2, special.Count);
        Assert.Equal(special.Count, special.Select(e => e.IsForgery).Distinct().Count());
        // A game never gets longer than two exhibits each, apart from a double act in a very small group.
        Assert.InRange(museum.State.Exhibits.Count(e => e.IsFinished && !e.IsMystery), count * 2 - 2, count * 2 + (count < 6 ? 2 : 0));
        var mysteries = museum.State.Exhibits.Where(e => e.IsMystery).ToList();
        Assert.Equal(count < 4 ? 0 : 2, mysteries.Count(e => e.IsFinished));
        Assert.Equal(mysteries.Count, mysteries.Select(e => e.PlayerId).Distinct().Count());
        Assert.Equal(count < 4 || special.Any(e => e.IsForgery) ? 0 : 2, museum.State.Exhibits.Count(e => e.IsDrawing && !e.IsForgery));
        Assert.All(players, p => Assert.InRange(museum.State.Statues.Single(s => s.PlayerId == p.Id).Facts.Count, 1, 2));
        Assert.Equal(museum.Standings()[0].Player.Id, museum.State.Statues[^1].PlayerId);
        Assert.Equal(museum.State.Prizes.Count, museum.State.Prizes.Select(p => p.PlayerId).Distinct().Count());
        museum.Next();
        Assert.Equal(MuseumPhase.Welcome, museum.State.Phase);
    }

    [Fact]
    public void Points_go_to_the_sharp_the_sneaky_and_the_star()
    {
        var museum = AtFirstGuess(5);
        var exhibit = museum.Current!;
        var guessers = players.Where(p => museum.CanGuess(p.Id)).ToList();
        var faker = guessers.First(p => exhibit.Fakers.Contains(p.Id));
        var fake = exhibit.Answers.Single(a => !a.IsTrue && a.AuthorIds.Contains(faker.Id));
        var others = guessers.Where(p => p != faker).ToList();
        Assert.NotNull(museum.Guess(faker, fake.Id));
        museum.Guess(faker, Truth(exhibit).Id);
        museum.Guess(others[0], Truth(exhibit).Id);
        museum.Guess(others[1], fake.Id);
        museum.Guess(others[2], fake.Id);
        museum.Next();
        museum.Next();
        var points = MuseumEngine.Points(exhibit);
        Assert.Equal(200, points[faker.Id]);
        Assert.Equal(100, points[others[0].Id]);
        Assert.Equal(100, points[exhibit.PlayerId]);
        Assert.False(points.ContainsKey(others[1].Id));
    }

    [Fact]
    public void The_star_scores_nothing_if_everyone_is_right()
    {
        var museum = AtFirstGuess(5);
        players.Where(p => museum.CanGuess(p.Id)).ToList().ForEach(p => museum.Guess(p, Truth(museum.Current!).Id));
        Assert.False(MuseumEngine.Points(museum.Current!).ContainsKey(museum.Current!.PlayerId));
    }

    [Fact]
    public void The_star_cannot_guess()
    {
        var museum = AtFirstGuess(4);
        Assert.NotNull(museum.Guess(players.Single(p => p.Id == museum.Current!.PlayerId), museum.Current!.Answers[0].Id));
    }

    [Fact]
    public void A_fake_that_matches_the_truth_is_not_shown_twice()
    {
        var museum = Start(5);
        museum.Next();
        players.ForEach(p => Write(museum, p, "  cold   GRAVY. "));
        museum.Next();
        Assert.Equal("Cold   GRAVY".Replace("   ", " "), Truth(museum.Current!).Text);
        Assert.Equal(4, museum.Current!.Answers.Count);
        Assert.Single(museum.Current.Answers, a => a.Text == "Cold GRAVY");
    }

    [Fact]
    public void A_fake_that_matches_the_truth_is_still_credited()
    {
        var museum = Start(5);
        museum.Next();
        players.ForEach(p => Write(museum, p, "Cold gravy"));
        museum.Next();
        ToGuess(museum);
        var writers = players.Where(p => museum.Current!.Fakers.Contains(p.Id)).Select(p => p.Name).Order();
        Assert.DoesNotContain("matchedBy\":[", Text(new MuseumViews(museum).Tv()));
        museum.Next();
        museum.Next();
        Assert.Equal(writers, ShownAnswers(museum).Single(a => a.IsTrue).MatchedBy.Order());
    }

    [Theory]
    [InlineData("\U0001F602", "\U0001F346")]
    [InlineData("\u00A350", "50%")]
    [InlineData("???", "!!!")]
    public void Fakes_that_only_differ_by_emoji_or_signs_keep_their_own_writers(string one, string other)
    {
        var museum = Start(5);
        museum.Next();
        foreach (var exhibit in museum.State.Exhibits.Where(e => !e.IsMystery && !e.IsSpecial))
        {
            Assert.Null(museum.SubmitText(players.Single(p => p.Id == exhibit.PlayerId), exhibit.Id, "The truth"));
            Assert.Null(museum.SubmitText(players.Single(p => p.Id == exhibit.Fakers[0]), exhibit.Id, one));
            Assert.Null(museum.SubmitText(players.Single(p => p.Id == exhibit.Fakers[1]), exhibit.Id, other));
        }
        museum.Next();
        ToGuess(museum);
        var fakers = museum.Current!.Fakers.Select(id => players.Single(p => p.Id == id).Name).ToList();
        museum.Next();
        museum.Next();
        var shown = ShownAnswers(museum);
        Assert.Equal([fakers[0]], shown.Single(a => a.Text == one).Authors);
        Assert.Equal([fakers[1]], shown.Single(a => a.Text == other).Authors);
    }

    [Fact]
    public void Somebody_who_leaves_is_still_credited_with_their_fake()
    {
        var museum = AtFirstGuess(6);
        var leaver = players.Single(p => p.Id == museum.Current!.Fakers[0]);
        players.Remove(leaver);
        museum.Next();
        museum.Next();
        Assert.Contains(ShownAnswers(museum), a => a.Authors.SequenceEqual([leaver.Name]));
    }

    private static List<(string? Text, bool IsTrue, List<string> Authors, List<string> MatchedBy)> ShownAnswers(MuseumEngine museum)
    {
        static List<string> Names(JsonElement names) => names.EnumerateArray().Select(n => n.GetString()!).ToList();
        using var view = JsonDocument.Parse(JsonSerializer.Serialize(new MuseumViews(museum).Tv(), new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        return view.RootElement.GetProperty("exhibit").GetProperty("answers").EnumerateArray()
            .Select(a => (a.GetProperty("text").GetString(), a.GetProperty("isTrue").GetBoolean(), Names(a.GetProperty("authors")), Names(a.GetProperty("matchedBy")))).ToList();
    }

    [Fact]
    public void The_museum_fills_in_for_anyone_who_does_not_finish()
    {
        var museum = Start(6);
        museum.Next();
        Assert.NotNull(museum.Next());
        foreach (var own in museum.State.Exhibits.Where(e => !e.IsSpecial && !e.IsMystery).Take(3))
        {
            Assert.Null(museum.SubmitText(players.Single(p => p.Id == own.PlayerId), own.Id, "The truth"));
        }
        museum.State.Exhibits.RemoveAll(e => e.IsSpecial);
        for (var i = 0; i < 3; i++)
        {
            Assert.Null(museum.Next());
            ToGuess(museum);
            Assert.Equal(4, museum.Current!.Answers.Count);
            museum.Next();
            museum.Next();
        }
        museum.Next();
        Assert.Equal(MuseumPhase.Scores, museum.State.Phase);
    }

    [Fact]
    public void Nobody_learns_the_answer_before_the_tv_gives_it_away()
    {
        var museum = AtFirstGuess(6);
        var exhibit = museum.Current!;
        foreach (var p in players.Where(p => museum.CanGuess(p.Id)))
        {
            museum.Guess(p, Truth(exhibit).Id);
        }
        void AssertHidden()
        {
            foreach (var view in players.Select(p => new MuseumViews(museum).ForPlayer(p)).Append(new MuseumViews(museum).Tv()))
            {
                Assert.DoesNotContain("\"isTrue\":true", Text(view));
                Assert.DoesNotContain("\"points\":[", Text(view));
            }
        }
        AssertHidden();
        Assert.DoesNotContain("believers\":[", Text(new MuseumViews(museum).Tv()));
        museum.Next();
        AssertHidden();
        for (var i = 0; i < exhibit.Answers.Count - 1; i++)
        {
            time = time.AddSeconds(6);
            Assert.True(museum.Tick());
            AssertHidden();
        }
        time = time.AddSeconds(6);
        Assert.True(museum.Tick());
        Assert.Contains("\"isTrue\":true", Text(new MuseumViews(museum).Tv()));
        time = time.AddMinutes(5);
        Assert.False(museum.Tick());
    }

    [Fact]
    public void Nobody_sees_what_others_are_writing()
    {
        var museum = Start(5);
        museum.Next();
        Write(museum, players[0], "Top secret");
        foreach (var view in players.Select(p => new MuseumViews(museum).ForPlayer(p)).Append(new MuseumViews(museum).Tv()))
        {
            Assert.DoesNotContain("Top secret", Text(view));
        }
        Assert.Contains("Top secret", Text(new MuseumViews(museum).ForHost(new HashSet<string>(), false)));
    }

    [Fact]
    public void The_host_can_take_an_answer_down()
    {
        var museum = Start(5);
        museum.Next();
        WriteAll(museum);
        var author = players[0];
        var own = museum.TasksFor(author.Id).First();
        Assert.Null(museum.Remove(own.Drafts[author.Id].Id));
        Assert.False(museum.HasFinishedWriting(author.Id));
        Write(museum, author);
        museum.Next();
        // Later fakes are replaced, and an exhibit without a real answer is dropped.
        var later = museum.State.Exhibits.Where(e => e != museum.Current && !e.IsMystery && !e.IsSpecial).ToList();
        museum.State.Exhibits.RemoveAll(e => e.IsMystery || e.IsSpecial);
        Assert.Null(museum.Remove(later[0].Drafts.Values.First(a => !a.IsTrue).Id));
        Assert.Null(museum.Remove(later[1].Drafts.Values.First(a => a.IsTrue).Id));
        museum.Next();
        museum.Next();
        museum.Next();
        museum.Next();
        Assert.Equal(later[0], museum.Current);
        Assert.Equal(4, museum.Current!.Answers.Count);
        museum.Next();
        museum.Next();
        museum.Next();
        museum.Next();
        Assert.Equal(later[2], museum.Current);
        Assert.Null(museum.Skip());
        Assert.Equal(later[3], museum.Current);
        Assert.Null(museum.Remove(museum.Current!.Drafts.Values.First().Id));
        Assert.Equal(MuseumPhase.Scores, museum.State.Phase);
    }

    [Fact]
    public void People_can_leave_and_arrive_part_way_through()
    {
        var museum = AtFirstGuess(6);
        var star = players.Single(p => p.Id == museum.Current!.PlayerId);
        players.Remove(star);
        players.Add(new Player { Name = "Late" });
        Assert.Null(museum.Guess(players[^1], museum.Current!.Answers[0].Id));
        for (var i = 0; i < 200 && museum.State.Phase != MuseumPhase.Finish; i++)
        {
            Text(new MuseumViews(museum).Tv());
            Text(new MuseumViews(museum).ForHost(new HashSet<string>(), true));
            players.ForEach(p => Text(new MuseumViews(museum).ForPlayer(p)));
            if (museum.State.Phase == MuseumPhase.Writing)
            {
                WriteAll(museum);
            }
            PlaySpecial(museum);
            Assert.Null(museum.Next());
        }
        Assert.Equal(6, museum.State.Statues.Count);
        Assert.Equal(MuseumPhase.Finish, museum.State.Phase);
    }

    [Fact]
    public void Questions_do_not_come_back_until_the_rest_have_been_used()
    {
        var museum = Start(10);
        for (var game = 0; game < 6; game++)
        {
            museum.State = new MuseumState();
            museum.Next();
        }
        Assert.All(history.Uses.Where(u => !u.Key.StartsWith("museum-round")), u => Assert.Equal(1, u.Value));
        Assert.InRange(history.Uses.Count, 55, 80);
    }

    [Fact]
    public void Every_question_is_complete()
    {
        Assert.Equal(Questions.Pairs.Length, Questions.Pairs.Distinct().Count());
        var all = Questions.Facts.Concat(Questions.WhatIfs).Concat(Questions.Sketches).Concat(Questions.Numbers).Concat(Questions.Paintings).ToList();
        Assert.True(Questions.Guesswork.Length >= 10);
        Assert.All(Questions.Numbers, q => Assert.StartsWith("How many ", q.ToThem));
        Assert.True(all.Count >= 150);
        Assert.Equal(all.Count, all.Select(q => q.Text).Distinct().Count());
        Assert.All(all, q => Assert.Contains("Gran", q.About("Gran")));
        Assert.All(all, q => Assert.DoesNotMatch(@"[\[\]|{}]", q.About("Gran") + q.ToThem));
        Assert.All(Questions.Facts.Concat(Questions.WhatIfs), q => Assert.Equal(3, q.Stock.Distinct().Count()));
        Assert.All(all.SelectMany(q => q.Stock), s => Assert.True(s.Length <= MuseumEngine.MaxLetters && !s.EndsWith('.') && char.IsUpper(s[0])));
    }

    [Fact]
    public void Pausing_stops_the_reveal()
    {
        var museum = AtFirstGuess(4);
        museum.Next();
        museum.TogglePause();
        time = time.AddMinutes(1);
        Assert.False(museum.Tick());
        museum.TogglePause();
        time = time.AddSeconds(6);
        Assert.True(museum.Tick());
    }

    [Theory]
    [InlineData(3, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(8, 2)]
    [InlineData(10, 3)]
    public void A_practice_gives_everyone_one_thing_to_write_then_starts_the_real_game(int count, int exhibits)
    {
        var people = Enumerable.Range(1, count).Select(i => new Player { Name = "Player " + i }).ToList();
        var museum = MuseumEngine.Start(() => people, new GameHistory(), new Random(1), isPractice: true);
        museum.Next();
        Assert.Equal(exhibits, museum.State.Exhibits.Count(e => !e.IsSpecial));
        Assert.Equal(count < 4 ? 2 : 3, museum.State.Exhibits.Count(e => e.IsSpecial));
        foreach (var player in people)
        {
            Assert.Null(museum.SubmitText(player, Assert.Single(museum.TasksFor(player.Id)).Id, "Answer from " + player.Name));
        }
        var phases = new HashSet<MuseumPhase>();
        for (var i = 0; i < 60 && museum.State.Phase != MuseumPhase.PracticeOver; i++)
        {
            phases.Add(museum.State.Phase);
            players.Clear();
            players.AddRange(people);
            PlaySpecial(museum);
            if (museum.Current is { IsSpecial: false } shown)
            {
                Assert.InRange(shown.Answers.Count, 3, 4);
            }
            Assert.NotNull(new MuseumViews(museum).Tv()["tutorial"]);
            museum.Next();
        }
        Assert.Equal(MuseumPhase.PracticeOver, museum.State.Phase);
        Assert.Contains(MuseumPhase.Value, phases);
        Assert.Equal(count >= 4, phases.Contains(MuseumPhase.Worst));
        Assert.Equal(count < 4 ? 0 : 3, museum.State.Restorations.Count);
        Assert.All(museum.State.Exhibits, e => Assert.True(e.IsFinished));
        museum.Next();
        Assert.Equal(MuseumPhase.Welcome, museum.State.Phase);
        Assert.False(museum.State.IsPractice);
        Assert.Empty(museum.State.Exhibits);
    }

    [Theory]
    [InlineData(3, false)]
    [InlineData(4, false)]
    [InlineData(10, false)]
    [InlineData(5, true)]
    public void The_tv_always_says_what_to_do_without_giving_anything_away(int count, bool isPractice)
    {
        players.AddRange(Enumerable.Range(1, count).Select(i => new Player { Name = $"Player {i}!" }));
        var museum = MuseumEngine.Start(() => players, history, new Random(3), () => time, isPractice);
        for (var step = 0; step < 400 && museum.State.Phase is not (MuseumPhase.Finish or MuseumPhase.PracticeOver); step++)
        {
            if (museum.State.Phase == MuseumPhase.Writing)
            {
                WriteAll(museum);
            }
            PlaySpecial(museum);
            var todo = new MuseumViews(museum).Tv()["todo"];
            if (museum.HasTimer || museum.State.Phase == MuseumPhase.Perform)
            {
                Assert.NotNull(todo);
            }
            if (museum.Current is { IsMystery: true } mystery && museum.State.Phase == MuseumPhase.Guess)
            {
                Assert.DoesNotContain(mystery.Name, Text(todo!));
            }
            Assert.Null(museum.Next());
        }
        Assert.True(museum.State.Phase is MuseumPhase.Finish or MuseumPhase.PracticeOver);
    }
}
