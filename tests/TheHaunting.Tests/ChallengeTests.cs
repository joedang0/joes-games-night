using TheHaunting.Game;

namespace TheHaunting.Tests;

public class ChallengeTests
{
    private static GameEngine Playing(ChallengeKind kind, int players = 9)
    {
        for (var seed = 0; ; seed++)
        {
            var engine = Bots.NewEngine(players, seed);
            engine.Next();
            engine.Next();
            engine.Next();
            if (engine.State.Challenge!.Kind == kind)
            {
                return engine;
            }
        }
    }

    [Fact]
    public void Wrong_picture_goes_to_every_murderer_and_some_innocents()
    {
        var engine = Playing(ChallengeKind.WrongPicture);
        var prompts = engine.State.Challenge!.Private;
        var wrong = prompts[engine.Living.First(p => p.Role == Role.Murderer).Id];
        Assert.All(engine.Living.Where(p => p.Role == Role.Murderer), p => Assert.Equal(wrong, prompts[p.Id]));
        Assert.InRange(engine.Living.Count(p => p.Role != Role.Murderer && prompts[p.Id] == wrong), 1, 2);
        Assert.Equal(2, prompts.Values.Distinct().Count());
        Assert.NotNull(engine.SubmitDrawing(engine.Living.First(), []));
        Assert.NotNull(engine.SubmitDrawing(engine.Living.First(), [[1, 2, 3]]));
        Assert.NotNull(engine.SubmitDrawing(engine.Living.First(), [[1, 2000]]));
    }

    [Theory]
    [InlineData(7)]
    [InlineData(10)]
    public void Dead_air_shares_every_digit_and_gives_one_innocent_a_wrong_one(int players)
    {
        var engine = Playing(ChallengeKind.DeadAir, players);
        var challenge = engine.State.Challenge!;
        var wrong = 0;
        for (var i = 0; i < challenge.Code.Length; i++)
        {
            var holders = challenge.Private.Where(p => p.Value.StartsWith($"Digit {i + 1} ")).ToList();
            Assert.True(holders.Count >= 2);
            foreach (var holder in holders.Where(h => h.Value[^1] != challenge.Code[i]))
            {
                wrong++;
                Assert.NotEqual(Role.Murderer, engine.Find(holder.Key)!.Role);
            }
        }
        Assert.Equal(1, wrong);
        Assert.NotNull(engine.SubmitAnswers(engine.Living.First(p => p.Id != challenge.OperatorId), [challenge.Code]));
        Assert.Null(engine.SubmitAnswers(engine.Find(challenge.OperatorId)!, [challenge.Code]));
        engine.Next();
        Assert.True(challenge.Won);
        Assert.Contains(engine.State.Clues, c => c.Proven);
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(4, false)]
    public void Blackout_needs_more_than_half_the_room(int correct, bool won)
    {
        var engine = Playing(ChallengeKind.Blackout);
        var challenge = engine.State.Challenge!;
        Assert.Single(Enumerable.Range(0, 12), i => challenge.Before[i] != challenge.After[i]);
        foreach (var player in engine.Living.Take(correct))
        {
            Assert.Null(engine.SubmitAnswers(player, [challenge.ChangedBox.ToString()]));
        }
        engine.Next();
        Assert.Equal(won, challenge.Won);
        Assert.Equal(won, engine.State.Clues.Count > 0);
    }

    [Fact]
    public void The_bomb_is_defused_only_once_everyone_has_held_it()
    {
        var engine = Playing(ChallengeKind.PassTheBomb);
        var challenge = engine.State.Challenge!;
        var first = engine.Living.First();
        Assert.NotNull(engine.SubmitAnswers(first, [engine.Living.Last().Id]));
        Assert.Null(engine.Next());
        Assert.True(engine.BombIsLive);
        Assert.InRange(engine.SecondsLeft!.Value, 35, 60);
        while (engine.BombIsLive)
        {
            var holder = engine.Find(challenge.HolderId)!;
            Assert.NotNull(engine.SubmitAnswers(holder, [holder.Id]));
            Assert.NotNull(engine.SubmitAnswers(engine.Living.First(p => p != holder), [holder.Id]));
            Assert.Null(engine.SubmitAnswers(holder, [engine.Living.First(p => !Challenges.HasHeld(challenge, p)).Id]));
        }
        Assert.Equal(9, challenge.Passes.Count);
        Assert.Null(engine.Next());
        Assert.True(challenge.Won);
    }

    [Fact]
    public void The_bomb_jumps_when_held_too_long_and_goes_off_when_time_runs_out()
    {
        var engine = Playing(ChallengeKind.PassTheBomb);
        var challenge = engine.State.Challenge!;
        engine.Next();
        Assert.False(engine.TickBomb());
        var holder = challenge.HolderId;
        challenge.HeldSince = DateTime.UtcNow.AddSeconds(-11);
        engine.TogglePause();
        Assert.False(engine.TickBomb());
        engine.TogglePause();
        challenge.HeldSince = DateTime.UtcNow.AddSeconds(-11);
        Assert.True(engine.TickBomb());
        Assert.NotEqual(holder, challenge.HolderId);
        Assert.True(challenge.Passes[^1].Jumped);

        engine.RemovePlayer(challenge.HolderId!);
        Assert.True(engine.TickBomb());
        Assert.True(engine.Find(challenge.HolderId)!.Alive);

        engine.State.TimerEndsAt = DateTime.UtcNow.AddSeconds(-1);
        Assert.True(engine.TickBomb());
        Assert.False(engine.BombIsLive);
        Assert.False(engine.TickBomb());
        engine.Next();
        Assert.False(challenge.Won);
    }

    [Fact]
    public void Only_murderers_and_the_host_can_see_the_fuse()
    {
        var engine = Playing(ChallengeKind.PassTheBomb);
        engine.Next();
        var views = new ViewBuilder(engine);
        Assert.Null(views.Tv()["timer"]);
        Assert.NotNull(views.ForHost(new HashSet<string>(), false)["timer"]);
        Assert.All(engine.Living, p =>
        {
            Assert.Null(views.ForPlayer(p)["timer"]);
            Assert.Equal(p.Role == Role.Murderer, views.ForPlayer(p)["fuse"] != null);
        });
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void The_prize_pot_survives_two_thieves_out_of_nine_and_hides_them_that_night(int thieves, bool won)
    {
        var engine = Playing(ChallengeKind.PrizePot);
        var stealing = engine.Living.Where(p => p.Role != Role.Murderer).Take(thieves).ToList();
        foreach (var player in engine.Living)
        {
            Assert.Null(engine.SubmitAnswers(player, [stealing.Contains(player) ? "steal" : "in"]));
        }
        Assert.NotNull(engine.SubmitAnswers(engine.Living.First(), ["both"]));
        engine.Next();
        Assert.Equal(won, engine.State.Challenge!.Won);

        while (engine.State.Phase != Phase.Night)
        {
            Assert.Null(engine.Next());
        }
        foreach (var murderer in engine.Living.Where(p => p.Role == Role.Murderer))
        {
            Assert.Null(engine.SubmitNight(murderer, new NightChoice(stealing[0].Id)));
        }
        engine.Next();
        Assert.Null(engine.State.VictimId);
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(4, false)]
    public void Ten_seconds_needs_half_the_room_to_be_close(int close, bool won)
    {
        var engine = Playing(ChallengeKind.TenSeconds);
        var challenge = engine.State.Challenge!;
        Assert.NotNull(engine.SubmitAnswers(engine.Living.First(), ["now"]));
        engine.Next();
        var tapped = 0;
        foreach (var player in engine.Living.Take(8))
        {
            challenge.StartedAt = DateTime.UtcNow.AddSeconds(tapped++ < close ? -9 : -14);
            Assert.Null(engine.SubmitAnswers(player, ["now"]));
            Assert.NotNull(engine.SubmitAnswers(player, ["now"]));
        }
        engine.Next();
        Assert.Equal(won, challenge.Won);
    }

    [Fact]
    public void Wire_lists_are_wrong_for_every_murderer_and_one_innocent()
    {
        var engine = Playing(ChallengeKind.CutTheWire);
        var challenge = engine.State.Challenge!;
        var safe = Challenges.Wires[challenge.SafeWire];
        var wrong = engine.Living.Where(p => !challenge.Private[p.Id].Contains(safe)).ToList();
        Assert.All(engine.Living.Where(p => p.Role == Role.Murderer), p => Assert.Contains(p, wrong));
        Assert.Single(wrong, p => p.Role != Role.Murderer);

        var voters = engine.Living.ToList();
        Assert.NotNull(engine.SubmitAnswers(voters[0], ["6"]));
        Assert.Null(engine.SubmitAnswers(voters[0], [challenge.SafeWire.ToString()]));
        Assert.Null(engine.SubmitAnswers(voters[1], [((challenge.SafeWire + 1) % 6).ToString()]));
        Assert.Null(Challenges.CutWire(challenge));
        Assert.Null(engine.SubmitAnswers(voters[2], [challenge.SafeWire.ToString()]));
        engine.Next();
        Assert.True(challenge.Won);
    }

    [Fact]
    public void Casting_call_takes_a_photo_or_a_drawing_and_has_no_winner()
    {
        var engine = Playing(ChallengeKind.CastingCall);
        var challenge = engine.State.Challenge!;
        var players = engine.Living.ToList();
        Assert.Null(engine.SubmitDrawing(players[0], [[1, 1, 2, 2]]));
        Assert.Null(engine.SubmitAudition(players[0]));
        Assert.Null(engine.SubmitDrawing(players[1], [[1, 1, 2, 2]]));
        Assert.Empty(challenge.Drawings.Keys.Intersect(challenge.Auditions.Keys));
        Assert.Equal(2, players.Count(p => Challenges.HasAnswered(challenge, p)));
        engine.Next();
        Assert.Null(challenge.Won);
        Assert.NotNull(engine.SubmitAudition(players[2]));
    }

    [Fact]
    public void Two_games_in_a_row_play_different_challenges()
    {
        var history = new GameHistory();
        var played = new List<ChallengeKind>();
        for (var game = 0; game < 3; game++)
        {
            var engine = Bots.NewEngine(7, game, history);
            for (var i = 0; i < 3; i++)
            {
                engine.Next();
            }
            played.Add(engine.State.Challenge!.Kind);
            engine.NewGame();
        }
        Assert.Equal(3, played.Distinct().Count());
    }

    [Fact]
    public void Proven_clues_are_always_true()
    {
        for (var seed = 0; seed < 400; seed++)
        {
            var engine = Bots.NewEngine(7 + seed % 4, seed);
            var bots = new Bots(engine, new Random(seed));
            while (engine.State.Phase != Phase.Credits)
            {
                bots.Act();
                var before = engine.State.Clues.Count;
                Assert.Null(engine.Next());
                foreach (var clue in engine.State.Clues.Skip(before).Where(c => c.Proven))
                {
                    var named = engine.State.Players.Where(p => System.Text.RegularExpressions.Regex.IsMatch(clue.Text, p.Name + @"\b")).ToList();
                    Assert.Equal(clue.Text.StartsWith("At least one"), named.Any(p => p.Role == Role.Murderer));
                }
            }
        }
    }
}
