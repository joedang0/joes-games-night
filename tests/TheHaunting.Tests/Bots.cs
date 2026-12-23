using System.Text.RegularExpressions;
using TheHaunting.Game;

namespace TheHaunting.Tests;

/// <summary>Plays whole games with simple bots: they follow the clues, but can't bluff or read faces.</summary>
public class Bots(GameEngine engine, Random random)
{
    public static readonly ContentLibrary Content = new(Path.Combine(AppContext.BaseDirectory, "Content"));

    private GameState State => engine.State;

    public static GameEngine NewEngine(int players, int seed, GameHistory? history = null, string? story = null)
    {
        var engine = new GameEngine(Content, history ?? new GameHistory(), new Random(seed));
        for (var i = 0; i < players; i++)
        {
            Assert.Null(engine.Join("Player" + i).Error);
        }
        engine.State.EpisodeChoice = story;
        return engine;
    }

    public void PlayUntil(Func<bool> done)
    {
        for (var step = 0; step < 400; step++)
        {
            if (done())
            {
                return;
            }
            Act();
            Assert.Null(engine.Next());
        }
        Assert.Fail("The game never finished.");
    }

    public void PlayToEnd() => PlayUntil(() => State.Phase == Phase.Credits);

    public void Act()
    {
        switch (State.Phase)
        {
            case Phase.Challenge: PlayChallenge(); break;
            case Phase.Sharing:
                foreach (var player in engine.Living)
                {
                    Assert.Null(engine.SubmitShare(player, "Written by " + player.Name));
                }
                break;
            case Phase.Vote:
                foreach (var voter in State.Players.Where(engine.CanVote))
                {
                    var target = engine.VoteOptions(voter)
                        .OrderBy(p => voter.Role == Role.Murderer && p.Role == Role.Murderer)
                        .ThenByDescending(p => Suspicion(voter, p)).First();
                    Assert.Null(engine.SubmitVote(voter, target.Id));
                }
                break;
            case Phase.Night:
                foreach (var player in engine.Living)
                {
                    var targets = engine.NightTargets(player).ToList();
                    var spares = player.Role == Role.Murderer && random.NextDouble() < 0.1;
                    Assert.Null(engine.SubmitNight(player, new NightChoice(spares || targets.Count == 0 ? null : targets[random.Next(targets.Count)].Id)));
                }
                break;
            case Phase.Debate when !State.IsFinale:
                if (engine.CanRingPhone)
                {
                    Assert.Null(engine.RingPhone());
                    var called = engine.Find(State.Call!.PlayerId)!;
                    Assert.Null(engine.AnswerCall(called));
                    Assert.Null(engine.HangUp(called));
                }
                if (engine.CanUseLieDetector)
                {
                    Assert.Null(engine.StartLieDetector(engine.Living.MaxBy(RoomMood)!.Id));
                    Act();
                }
                break;
            case Phase.HotSeat when !State.LieTest!.Revealed:
                var seated = engine.Find(State.LieTest.PlayerId)!;
                Assert.Null(engine.SubmitLieAnswers(seated, State.LieTest.Questions.Select(q => seated.Role != Role.Murderer && q.Truth).ToList()));
                break;
            case Phase.AdvertVote:
                foreach (var judge in State.Players.Where(engine.CanJudgeAdvert))
                {
                    Assert.Null(engine.SubmitAdvertVote(judge, State.Advert!.PlayerIds[random.Next(2)]));
                }
                break;
            case Phase.Ghosts:
                foreach (var player in engine.Living)
                {
                    Assert.Null(engine.SubmitLastWords(player, [[10, 10, 20, 20]]));
                }
                foreach (var ghost in State.Players.Where(p => !p.Alive))
                {
                    var named = engine.Living.Where(p => Names(ghost.Fragment!, p)).ToList();
                    var subject = named.Count > 0 ? named[random.Next(named.Count)] : engine.Living.First();
                    var trust = ghost.Role == Role.Murderer ? subject.Role == Role.Murderer : ghost.Fragment!.Contains("not a murderer");
                    Assert.Null(engine.SubmitMessage(ghost, new GhostMessage(subject.Id, trust)));
                }
                break;
            case Phase.Choice:
                foreach (var player in engine.Living)
                {
                    var worst = engine.Living.Where(p => p != player).Max(p => Suspicion(player, p));
                    Assert.Null(engine.SubmitChoice(player, player.Role == Role.Murderer || worst < 0.75));
                }
                break;
        }
    }

    /// <summary>Players spot most of the odd drawings, though some are too bad to tell.</summary>
    private readonly HashSet<string> sawWrongPicture = [];

    private void PlayChallenge()
    {
        var challenge = State.Challenge!;
        if (Challenges.NeedsStart(challenge))
        {
            Assert.Null(engine.Next());
        }
        if (challenge.Kind == ChallengeKind.PassTheBomb)
        {
            for (var pass = 0; pass < engine.Living.Count() * 1.4 && engine.BombIsLive; pass++)
            {
                var holder = engine.Find(challenge.HolderId)!;
                var target = engine.Living.Where(p => p != holder)
                    .OrderBy(p => Challenges.HasHeld(challenge, p) == (random.NextDouble() < (holder.Role == Role.Murderer ? 0.3 : 0.9)))
                    .ThenBy(_ => random.Next()).First();
                Assert.Null(engine.SubmitAnswers(holder, [target.Id]));
            }
            return;
        }
        if (challenge.Kind is ChallengeKind.WrongPicture or ChallengeKind.CastingCall)
        {
            var odd = challenge.Private.GroupBy(p => p.Value).MinBy(g => g.Count())!;
            sawWrongPicture.UnionWith(odd.Where(_ => random.NextDouble() < 0.7).Select(p => p.Key));
        }
        foreach (var player in engine.Living.Where(p => Challenges.IsExpected(challenge, p)))
        {
            if (challenge.Kind == ChallengeKind.TenSeconds)
            {
                challenge.StartedAt = DateTime.UtcNow.AddSeconds(-(player.Role == Role.Murderer ? 13 : 7.8 + random.NextDouble() * 4.4));
            }
            var error = challenge.Kind switch
            {
                ChallengeKind.CastingCall => random.Next(2) == 0 ? engine.SubmitAudition(player) : engine.SubmitDrawing(player, [[10, 10, 20, 20]]),
                ChallengeKind.TenSeconds => engine.SubmitAnswers(player, ["now"]),
                ChallengeKind.PrizePot => engine.SubmitAnswers(player, [random.NextDouble() < (player.Role == Role.Murderer ? 0.6 : 0.15) ? "steal" : "in"]),
                ChallengeKind.CutTheWire => engine.SubmitAnswers(player, [(player.Role != Role.Murderer && random.NextDouble() < 0.5 ? challenge.SafeWire : random.Next(6)).ToString()]),
                ChallengeKind.WrongPicture => engine.SubmitDrawing(player, [[10, 10, 20, 20]]),
                ChallengeKind.DeadAir => engine.SubmitAnswers(player, [random.NextDouble() < 0.6 ? challenge.Code : new string('x', 0).PadLeft(challenge.Code.Length, '0')]),
                ChallengeKind.Blackout => engine.SubmitAnswers(player, [player.Role != Role.Murderer && random.NextDouble() < 0.7 ? challenge.ChangedBox.ToString() : "0"]),
                _ => engine.SubmitAnswers(player, challenge.Questions.Select(q => engine.Living
                    .OrderBy(p => random.NextDouble() < 0.5 ? 0 : 1).ThenBy(p => p.Id).First().Id).ToList())
            };
            Assert.Null(error);
        }
    }

    private static bool Names(string text, Player player) => Regex.IsMatch(text, player.Name + @"\b");

    /// <summary>A real room rallies around the same suspects, so part of the guesswork is shared.</summary>
    private double RoomMood(Player target) => new Random(HashCode.Combine(target.Id, State.Round, State.GameId)).NextDouble();

    private double Suspicion(Player voter, Player target)
    {
        var score = random.NextDouble() * 0.2 + RoomMood(target) * 0.4;
        foreach (var clue in State.Clues.Where(c => Names(c.Text, target)))
        {
            if (clue.Proven)
            {
                if (clue.Text.Contains("not a murderer"))
                {
                    return -10;
                }
                score += 0.6;
            }
            else
            {
                score += clue.Text.StartsWith("Trust") ? -0.25 : 0.25;
            }
        }
        if (sawWrongPicture.Contains(target.Id))
        {
            score += 0.4;
        }
        if (State.Footage.Any(f => f.PlayerIds.Contains(target.Id)))
        {
            score += 0.2;
        }
        if (State.LieTest is { Revealed: true } test && test.PlayerId == target.Id)
        {
            score += test.Lies * 0.2 - 0.2;
        }
        if (voter.Notes.Any(n => n.Text.StartsWith(target.Name + " left")))
        {
            score += 0.4;
        }
        return score;
    }
}
