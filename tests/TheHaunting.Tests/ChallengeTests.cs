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
