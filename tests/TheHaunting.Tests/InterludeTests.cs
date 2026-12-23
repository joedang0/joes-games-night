using TheHaunting.Game;

namespace TheHaunting.Tests;

public class InterludeTests
{
    private static GameEngine At(Func<GameEngine, bool> wanted, int players = 9)
    {
        for (var seed = 1; seed < 3000; seed++)
        {
            var engine = Bots.NewEngine(players, seed);
            new Bots(engine, new Random(seed)).PlayUntil(() => wanted(engine) || engine.State.Phase == Phase.Credits);
            if (wanted(engine))
            {
                return engine;
            }
        }
        throw new InvalidOperationException("No game reached that point.");
    }

    private static void SkipTo(GameEngine engine, Phase phase)
    {
        for (var i = 0; i < 12 && engine.State.Phase != phase; i++)
        {
            Assert.Null(engine.Next());
        }
        Assert.Equal(phase, engine.State.Phase);
    }

    /// <summary>Rings phones in fresh first-day debates until the wanted kind of call comes up.</summary>
    private static (GameEngine Engine, Player Player) Called(CallKind kind)
    {
        for (var seed = 1; ; seed++)
        {
            var engine = Bots.NewEngine(9, seed);
            new Bots(engine, new Random(seed)).PlayUntil(() => engine.State.Phase == Phase.Debate);
            Assert.Null(engine.RingPhone());
            var player = engine.Find(engine.State.Call!.PlayerId)!;
            if (engine.State.Call.Kind == kind)
            {
                return (engine, player);
            }
        }
    }

    [Fact]
    public void Monty_calls_once_a_day_and_only_the_right_person_can_answer()
    {
        var (engine, player) = Called(CallKind.Tip);
        Assert.NotNull(engine.RingPhone());
        Assert.NotNull(engine.AnswerCall(engine.Living.First(p => p != player)));
        Assert.Null(engine.AnswerCall(player));
        Assert.NotNull(engine.AnswerCall(player));
        Assert.Contains(player.Notes, n => n.Text.Contains(engine.State.Call!.Text));
        Assert.NotEqual(Role.Murderer, player.Role);
        SkipTo(engine, Phase.Vote);
        Assert.NotNull(engine.RingPhone());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_bribe_keeps_its_taker_alive_only_if_they_vote_as_told(bool obeys)
    {
        var (engine, player) = Called(CallKind.Bribe);
        Assert.Null(engine.AnswerCall(player));
        SkipTo(engine, Phase.Vote);
        var target = engine.Find(engine.State.Call!.TargetId)!;
        var other = engine.Living.First(p => p != player && p != target);
        Assert.Null(engine.SubmitVote(player, obeys ? target.Id : other.Id));
        SkipTo(engine, Phase.Night);
        foreach (var murderer in engine.Living.Where(p => p.Role == Role.Murderer))
        {
            Assert.Null(engine.SubmitNight(murderer, new NightChoice(player.Id)));
        }
        if (engine.Living.All(p => p.Role != Role.Murderer))
        {
            return;
        }
        SkipTo(engine, Phase.Morning);
        Assert.Equal(obeys, player.Alive);
    }

    [Fact]
    public void Ignoring_a_threat_makes_the_studio_turn_on_you()
    {
        var (engine, player) = Called(CallKind.Threat);
        Assert.Null(engine.AnswerCall(player));
        SkipTo(engine, Phase.Vote);
        Assert.Null(engine.SubmitVote(player, engine.State.Call!.TargetId));
        SkipTo(engine, Phase.Messages);
        Assert.Contains(engine.State.Clues, c => c.AuthorId == null && c.Text == $"Don't trust {player.Name}.");
    }

    [Fact]
    public void Footage_always_shows_an_innocent_and_agrees_with_the_camera_operator()
    {
        var shown = 0;
        for (var seed = 0; seed < 300; seed++)
        {
            var engine = Bots.NewEngine(9, seed);
            new Bots(engine, new Random(seed)).PlayUntil(() => engine.State.Phase is Phase.Footage or Phase.Credits);
            if (engine.State.Phase != Phase.Footage)
            {
                continue;
            }
            shown++;
            var people = engine.State.Footage[^1].PlayerIds.Select(id => engine.Find(id)!).ToList();
            Assert.Equal(2, people.Distinct().Count());
            Assert.All(people, p => Assert.True(p.Alive));
            Assert.Contains(people, p => p.Role is Role.Contestant or Role.Watcher);
            var notes = engine.State.Players.First(p => p.Role == Role.Watcher).Notes.Where(n => n.Round == engine.State.Round);
            Assert.DoesNotContain(notes, n => people.Any(p => n.Text.StartsWith(p.Name + " did not leave")));
        }
        Assert.True(shown > 200);
    }

    [Fact]
    public void Only_the_victims_last_words_are_shown()
    {
        var engine = At(e => e.State.Phase == Phase.Ghosts && e.State.VictimId != null);
        Assert.NotNull(engine.SubmitLastWords(engine.Living.First(), []));
        foreach (var player in engine.Living)
        {
            Assert.Null(engine.SubmitLastWords(player, [[engine.State.Players.IndexOf(player), 7]]));
        }
        var victim = engine.Find(engine.State.VictimId)!;
        SkipTo(engine, Phase.Morning);
        var tv = System.Text.Json.JsonSerializer.Serialize(new ViewBuilder(engine).Tv(), GameService.Json);
        Assert.Contains($"\"lastWords\":[[{engine.State.Players.IndexOf(victim)},7]]", tv);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(tv, "lastWords"));
    }

    [Fact]
    public void The_advert_pairs_rivals_and_its_winner_cannot_be_murdered_that_night()
    {
        var engine = At(e => e.State.Phase == Phase.Advert
            && e.State.Ballots.Any(b => b.Round == 2 && e.Find(b.VoterId)!.Alive && e.Find(b.TargetId)!.Alive));
        var performers = engine.State.Advert!.PlayerIds;
        Assert.Contains(engine.State.Ballots, b => b.Round == 2 && performers.Contains(b.VoterId) && performers.Contains(b.TargetId));
        SkipTo(engine, Phase.AdvertVote);
        Assert.NotNull(engine.SubmitAdvertVote(engine.Find(performers[0])!, performers[0]));
        var star = engine.Find(performers[1])!;
        foreach (var judge in engine.State.Players.Where(engine.CanJudgeAdvert))
        {
            Assert.Null(engine.SubmitAdvertVote(judge, star.Id));
        }
        SkipTo(engine, Phase.Night);
        Assert.Equal(star.Id, engine.State.Advert.WinnerId);
        Assert.All(engine.Living.Where(p => p.Role == Role.Murderer), m => Assert.DoesNotContain(star, engine.NightTargets(m)));
    }

    [Fact]
    public void The_lie_detector_counts_lies_works_once_and_returns_to_the_debate()
    {
        var engine = At(e => e.State.Phase == Phase.Debate && e.CanUseLieDetector);
        var player = engine.Living.First();
        engine.AddTime(-30);
        var before = engine.SecondsLeft!.Value;
        Assert.Null(engine.StartLieDetector(player.Id));
        var test = engine.State.LieTest!;
        Assert.NotNull(engine.SubmitLieAnswers(engine.Living.Last(), [true, true, true]));
        Assert.NotNull(engine.SubmitLieAnswers(player, [true]));
        Assert.Null(engine.SubmitLieAnswers(player, test.Questions.Select((q, i) => i == 0 ? q.Truth : !q.Truth).ToList()));
        Assert.Null(engine.Next());
        Assert.Equal(Phase.HotSeat, engine.State.Phase);
        Assert.Equal(2, test.Lies);
        Assert.Null(engine.Next());
        Assert.Equal(Phase.Debate, engine.State.Phase);
        Assert.InRange(engine.SecondsLeft!.Value, before - 5, before + 1);
        Assert.NotNull(engine.StartLieDetector(player.Id));
    }

    [Fact]
    public void Leaving_the_hot_seat_unused_or_empty_keeps_the_lie_detector_available()
    {
        var engine = At(e => e.State.Phase == Phase.Debate && e.CanUseLieDetector);
        Assert.Null(engine.StartLieDetector(engine.Living.First().Id));
        Assert.Null(engine.Next());
        Assert.True(engine.CanUseLieDetector);
        var leaver = engine.Living.First();
        Assert.Null(engine.StartLieDetector(leaver.Id));
        engine.RemovePlayer(leaver.Id);
        Assert.Equal(Phase.Debate, engine.State.Phase);
        Assert.True(engine.CanUseLieDetector);
    }

    [Fact]
    public void Awards_match_how_everybody_really_voted()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var engine = Bots.NewEngine(7 + seed % 4, seed);
            new Bots(engine, new Random(seed)).PlayToEnd();
            Assert.Null(engine.Next());
            Assert.Equal(Phase.Awards, engine.State.Phase);
            Assert.InRange(engine.State.Awards.Count, 2, 5);
            Assert.Equal(engine.State.Winner == Role.Murderer, engine.State.Awards.Any(a => a.Title == "Best liar"));
            foreach (var accused in engine.State.Awards.Where(a => a.Title == "Most wrongly accused"))
            {
                var votes = engine.State.Ballots.Where(b => !b.IsRevote && engine.Find(b.TargetId)!.Role != Role.Murderer).GroupBy(b => b.TargetId).ToDictionary(g => g.Key, g => g.Count());
                Assert.Equal(votes.Values.Max(), votes[accused.PlayerId]);
            }
            Assert.NotNull(engine.Next());
        }
    }
}
