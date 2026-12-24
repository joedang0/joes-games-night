using System.Text.Json;
using TheHaunting.Game;
using TheHaunting.Party;

namespace TheHaunting.Tests;

public class PartyTests
{
    private static readonly string[] Names = ["Dave", "Gran", "Tom", "Priya", "Lou", "Mags", "Ken", "Sue", "Bart", "Wilma"];

    private DateTime now = new(2026, 12, 25, 20, 0, 0, DateTimeKind.Utc);
    private readonly List<Player> players = [];
    private readonly GameHistory history = new();

    private void Seat(int count, bool isPretend = false)
    {
        players.Clear();
        players.AddRange(Names.Take(count).Select(n => new Player { Name = n, IsPretend = isPretend }));
    }

    private BingoGame Bingo(int count, int seed = 1, bool isPractice = false)
    {
        Seat(count);
        return BingoGame.Start(() => players, history, new Random(seed), () => now, isPractice);
    }

    private OverloadedGame Docks(int count, int seed = 1, bool isPractice = false)
    {
        Seat(count);
        return OverloadedGame.Start(() => players, history, new Random(seed), () => now, isPractice);
    }

    private static string Json(object? view) => JsonSerializer.Serialize(view, GameService.Json);

    // ---------- Pop-up Bingo ----------

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(10)]
    public void Bingo_plays_three_cards_and_everybody_with_the_top_score_wins(int count)
    {
        for (var seed = 0; seed < 40; seed++)
        {
            var game = Bingo(count, seed);
            var (balls, prizes, visits) = (0, 0, 0);
            for (var i = 0; i < 400 && game.State.Phase != BingoPhase.Winner; i++)
            {
                var called = game.State.Called;
                game.Next();
                balls += game.State.Called > called ? 1 : 0;
                prizes += game.State.Phase == BingoPhase.Prize ? 1 : 0;
                visits += game.State.Phase == BingoPhase.Logan ? 1 : 0;
            }
            Assert.Equal(BingoPhase.Winner, game.State.Phase);
            Assert.Equal((BingoGame.CardsPerGame, 2 * BingoGame.CardsPerGame), (game.State.CardNumber, prizes));
            Assert.InRange(balls, 27, 75);
            // He's always due before anybody can have a full house.
            Assert.Equal(BingoGame.CardsPerGame, visits);
            Assert.Contains(game.State.Scores, s => s.Value > 0);
        }
    }

    [Fact]
    public void A_missed_number_waits_to_be_tapped_and_an_uncalled_one_is_refused()
    {
        var game = Bingo(3);
        game.Next();
        game.Next();
        var ball = game.State.Balls[0];
        var holder = players.First(p => game.State.Cards[p.Id].Contains(ball));
        game.Next();
        Assert.Null(game.Tap(holder, ball));
        Assert.Contains(ball, game.State.Tapped[holder.Id]);
        Assert.Equal(BingoGame.TapPoints, game.ScoreOf(holder));
        game.Tap(holder, ball);
        Assert.Equal(BingoGame.TapPoints, game.ScoreOf(holder));
        var uncalled = game.State.Cards[holder.Id].First(n => !game.State.Balls.Take(2).Contains(n));
        Assert.Contains("hasn't been called", game.Tap(holder, uncalled));
    }

    [Fact]
    public void Winners_on_the_same_ball_both_get_the_prize_and_the_tv_keeps_quiet_until_they_shout()
    {
        var game = Bingo(3);
        game.State.Cards[players[0].Id] = [1, 2, 3, 4, 5, 6, 7, 8, 9];
        game.State.Cards[players[1].Id] = [1, 2, 3, 10, 11, 12, 13, 14, 15];
        game.State.Cards[players[2].Id] = [17, 18, 19, 20, 21, 22, 23, 24, 25];
        game.State.Balls = [1, 2, 3, .. Enumerable.Range(4, 22)];
        game.State.LoganAt = 20;
        for (var i = 0; i < 4; i++)
        {
            game.Next();
        }
        Assert.Equal(BingoPhase.Claim, game.State.Phase);
        var tv = Json(game.Tv());
        Assert.Contains("\"winning\":2", tv);
        Assert.Contains("\"winnerIds\":[]", tv);
        Assert.Contains("\"hasWon\":true", Json(game.ForPlayer(players[0])));
        Assert.Contains("\"hasWon\":false", Json(game.ForPlayer(players[2])));
        Assert.NotNull(game.Tap(players[2], BingoGame.Shout));
        Assert.Null(game.Tap(players[0], BingoGame.Shout));
        Assert.Equal(BingoPhase.Claim, game.State.Phase);
        Assert.Null(game.Tap(players[1], BingoGame.Shout));
        Assert.Equal(BingoPhase.Prize, game.State.Phase);
        Assert.Equal(BingoGame.LinePoints + 3 * BingoGame.TapPoints, game.ScoreOf(players[0]));
        Assert.Equal(game.ScoreOf(players[0]), game.ScoreOf(players[1]));
    }

    [Fact]
    public void Logan_gives_everybody_one_free_number()
    {
        var game = Bingo(4);
        while (game.State.Phase != BingoPhase.Logan)
        {
            game.Next();
        }
        var free = game.State.Cards[players[0].Id].Where(n => !game.State.Balls.Take(game.State.Called).Contains(n)).ToList();
        Assert.Null(game.Tap(players[0], free[0]));
        Assert.NotNull(game.Tap(players[0], free[1]));
        game.Next();
        // Anybody who didn't choose gets one anyway.
        Assert.Equal(4, game.State.Gifts.Count);
        Assert.NotEqual(BingoPhase.Logan, game.State.Phase);
    }

    [Fact]
    public void The_next_number_is_only_on_the_tablet()
    {
        var game = Bingo(3);
        game.Next();
        Assert.Contains("\"nextBall\":" + game.State.Balls[0], Json(game.ForHost(new HashSet<string>(), false)));
        Assert.DoesNotContain("nextBall", Json(game.Tv()) + Json(game.ForPlayer(players[0])));
        Assert.DoesNotContain(game.State.Rhymes[game.State.Balls[0]], Json(game.Tv()));
    }

    [Fact]
    public void Somebody_who_joins_or_leaves_halfway_through_a_card_does_not_stop_it()
    {
        var game = Bingo(3);
        game.Next();
        game.Next();
        players.Add(new Player { Name = "Late" });
        Assert.Contains("next game", game.Tap(players[3], 5));
        players.RemoveAt(0);
        while (game.State.Phase != BingoPhase.Scores)
        {
            game.Next();
            Json(game.Tv());
            Json(game.ForHost(new HashSet<string>(), true));
            players.ForEach(p => Json(game.ForPlayer(p)));
        }
        game.Next();
        Assert.Contains(players[^1].Id, game.State.Cards.Keys);
    }

    // ---------- Overloaded ----------

    [Fact]
    public void Every_pair_has_a_clear_answer_and_neither_side_is_a_giveaway()
    {
        foreach (var pair in Cargo.Pairs.Concat(Cargo.LoganPairs))
        {
            var (one, other) = (Cargo.Find(pair.One).Kilos * pair.OneCount, Cargo.Find(pair.Other).Kilos * pair.OtherCount);
            Assert.True(Math.Max(one, other) / Math.Min(one, other) >= 1.35, $"{pair} is too close.");
        }
        var several = Cargo.Pairs.Where(p => p.OtherCount > 1).ToList();
        var singleWins = several.Count(p => Cargo.Find(p.One).Kilos > Cargo.Find(p.Other).Kilos * p.OtherCount);
        Assert.InRange(singleWins / (double)several.Count, 0.3, 0.7);
        Assert.True(Cargo.Pairs.Length >= 100);
        Assert.Equal(Cargo.Pairs.Length, Cargo.Pairs.Select(p => (p.One, p.Other)).Distinct().Count());
    }

    [Fact]
    public void The_last_load_offers_three_different_amounts_with_the_right_one_in_any_place()
    {
        var random = new Random(3);
        foreach (var (small, big) in Cargo.Finals)
        {
            var right = Cargo.Balance(Cargo.Find(small), Cargo.Find(big));
            var places = new HashSet<int>();
            for (var i = 0; i < 60; i++)
            {
                var guesses = Cargo.Guesses(right, random);
                Assert.Equal(3, guesses.Distinct().Count());
                Assert.Equal(guesses.Order(), guesses);
                places.Add(guesses.IndexOf(right));
            }
            Assert.Equal(3, places.Count);
            Assert.DoesNotContain(-1, places);
        }
    }

    [Theory]
    [InlineData(false, OverloadedGame.Rounds)]
    [InlineData(true, OverloadedGame.PracticeRounds)]
    public void Overloaded_plays_every_load_with_logan_once(bool isPractice, int rounds)
    {
        for (var seed = 0; seed < 40; seed++)
        {
            var game = Docks(4, seed, isPractice);
            var (loads, logans, fact) = (0, 0, 0);
            for (var i = 0; i < 100 && game.State.Phase is not (DockPhase.Winner or DockPhase.PracticeOver); i++)
            {
                game.Next();
                if (game.State.Phase == DockPhase.Choose)
                {
                    loads++;
                    logans += game.IsLogans ? 1 : 0;
                    game.Tap(players[0], game.Correct);
                    game.Tap(players[1], game.Correct == 0 ? 1 : 0);
                }
                if (game.State.Phase == DockPhase.Drop && !game.State.IsSettled)
                {
                    fact++;
                }
            }
            Assert.Equal((rounds, 1, rounds), (loads, logans, fact));
            Assert.Equal((rounds - 1) * OverloadedGame.Points + OverloadedGame.FinalPoints, game.ScoreOf(players[0]));
            Assert.Equal(0, game.ScoreOf(players[1]));
        }
    }

    [Fact]
    public void Weights_and_choices_stay_secret_until_the_drop_and_points_until_the_ship_settles()
    {
        var game = Docks(3);
        game.Next();
        game.Tap(players[0], 0);
        Assert.Null(game.Tap(players[0], game.Correct));
        var tv = Json(game.Tv());
        Assert.Contains("\"weight\":null", tv);
        Assert.Contains("\"correct\":null", tv);
        Assert.Contains("\"choices\":null", tv);
        Assert.Contains("\"answer\":\"", Json(game.ForHost(new HashSet<string>(), false)));
        game.Next();
        Assert.NotNull(game.Tap(players[1], 0));
        Assert.Contains("\"isRight\":null", Json(game.ForPlayer(players[0])));
        now += TimeSpan.FromSeconds(4);
        game.TogglePause();
        now += TimeSpan.FromMinutes(5);
        Assert.False(game.Tick());
        game.TogglePause();
        Assert.False(game.Tick());
        now += TimeSpan.FromSeconds(OverloadedGame.DropSeconds);
        Assert.True(game.Tick());
        Assert.Equal(OverloadedGame.Points, game.ScoreOf(players[0]));
        Assert.Contains("\"isRight\":true", Json(game.ForPlayer(players[0])));
    }

    [Fact]
    public void Skipping_swaps_the_load_without_using_up_a_round()
    {
        var game = Docks(2);
        game.Next();
        var before = (game.State.Left.ThingId, game.State.Right.ThingId);
        Assert.Null(game.Skip());
        Assert.Equal(1, game.State.Round);
        Assert.NotEqual(before, (game.State.Left.ThingId, game.State.Right.ThingId));
    }

    // ---------- Both ----------

    [Theory]
    [InlineData(BingoGame.GameId)]
    [InlineData(OverloadedGame.GameId)]
    public void A_practice_runs_with_only_made_up_players_and_can_be_saved_at_any_point(string id)
    {
        Seat(5, isPretend: true);
        IPartyGame game = id == BingoGame.GameId
            ? BingoGame.Start(() => players, history, new Random(5), () => now, true)
            : OverloadedGame.Start(() => players, history, new Random(5), () => now, true);
        var tips = 0;
        for (var i = 0; i < 60 && !game.IsPracticeOver; i++)
        {
            now += TimeSpan.FromSeconds(20);
            for (var turn = 0; turn < 12; turn++)
            {
                players.ForEach(p => game.PlayFor(p));
            }
            tips += Json(game.Tv()).Contains("\"tip\":null") ? 0 : 1;
            game.Restore(game.Save());
            Json(game.ForHost(new HashSet<string>(), true));
            Assert.Null(game.Next());
        }
        Assert.True(game.IsPracticeOver);
        Assert.InRange(tips, 4, 20);
    }

    [Fact]
    public void Everything_that_can_appear_has_a_drawing()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "../../../../../src/TheHaunting/wwwroot");
        var pictures = File.ReadAllText(Path.Combine(root, "bingo/pictures.js"));
        Assert.All(BingoCalls.All, call => Assert.Contains($"  {call.Picture}: ", pictures));
        var cargo = File.ReadAllText(Path.Combine(root, "overloaded/cargo.js"));
        Assert.All(Cargo.Things, thing => Assert.Contains($"  {thing.Id}: ", cargo));
    }
}
