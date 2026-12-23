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
        if (museum.Current!.IsMystery)
        {
            museum.Skip();
        }
        Assert.Equal(MuseumPhase.Perform, museum.State.Phase);
        museum.Next();
        Assert.Equal(MuseumPhase.Guess, museum.State.Phase);
    }

    private MuseumEngine AtMystery(int count)
    {
        var museum = AtFirstGuess(count);
        while (!museum.Current!.IsMystery)
        {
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
    public void A_whole_game_gives_everyone_two_exhibits_and_one_statue(int count)
    {
        var museum = Start(count);
        var random = new Random(count);
        for (var i = 0; i < 400 && museum.State.Phase != MuseumPhase.Finish; i++)
        {
            if (museum.State.Phase == MuseumPhase.Writing)
            {
                Assert.All(players, p => Assert.Equal(3, museum.TasksFor(p.Id).Count(e => !e.IsMystery)));
                Assert.Equal(count < 4 ? 0 : 1, players.Sum(p => museum.TasksFor(p.Id).Count(e => e.IsMystery)));
                Assert.All(players, p => Assert.Equal(p.Id, museum.TasksFor(p.Id).First().PlayerId));
                WriteAll(museum);
            }
            if (museum.State.Phase == MuseumPhase.Guess)
            {
                var exhibit = museum.Current!;
                Assert.Equal(exhibit.IsMystery ? count : exhibit.IsDrawing ? 3 : 4, exhibit.Answers.Count);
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
        Assert.Equal(count * 2, museum.State.Exhibits.Count(e => e.IsFinished && !e.IsMystery));
        var mysteries = museum.State.Exhibits.Where(e => e.IsMystery).ToList();
        Assert.Equal(count < 4 ? 0 : 2, mysteries.Count(e => e.IsFinished));
        Assert.Equal(mysteries.Count, mysteries.Select(e => e.PlayerId).Distinct().Count());
        Assert.Equal(count < 4 ? 0 : 2, museum.State.Exhibits.Count(e => e.IsDrawing));
        Assert.All(players, p => Assert.Equal(2, museum.State.Statues.Single(s => s.PlayerId == p.Id).Facts.Count));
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
    public void The_museum_fills_in_for_anyone_who_does_not_finish()
    {
        var museum = Start(6);
        museum.Next();
        Assert.NotNull(museum.Next());
        foreach (var p in players.Take(3))
        {
            var own = museum.TasksFor(p.Id).First();
            museum.SubmitText(p, own.Id, "The truth");
        }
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
        var later = museum.State.Exhibits.Where(e => e != museum.Current && !e.IsMystery).ToList();
        museum.State.Exhibits.RemoveAll(e => e.IsMystery);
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
        Assert.All(history.Uses, u => Assert.Equal(1, u.Value));
        Assert.Equal(66, history.Uses.Count);
    }

    [Fact]
    public void Every_question_is_complete()
    {
        var all = Questions.Facts.Concat(Questions.WhatIfs).Concat(Questions.Sketches).ToList();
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
        Assert.Equal(exhibits, museum.State.Exhibits.Count);
        foreach (var player in people)
        {
            Assert.Null(museum.SubmitText(player, Assert.Single(museum.TasksFor(player.Id)).Id, "Answer from " + player.Name));
        }
        for (var i = 0; i < 30 && museum.State.Phase != MuseumPhase.PracticeOver; i++)
        {
            Assert.InRange(museum.Current?.Answers.Count ?? 4, 3, 4);
            Assert.NotNull(new MuseumViews(museum).Tv()["tutorial"]);
            museum.Next();
        }
        Assert.Equal(MuseumPhase.PracticeOver, museum.State.Phase);
        Assert.All(museum.State.Exhibits, e => Assert.True(e.IsFinished));
        museum.Next();
        Assert.Equal(MuseumPhase.Welcome, museum.State.Phase);
        Assert.False(museum.State.IsPractice);
        Assert.Empty(museum.State.Exhibits);
    }
}
