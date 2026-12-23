using System.Text.Json;
using TheHaunting.Game;

namespace TheHaunting.Tests;

/// <summary>Changes secrets behind a screen's back. If its view changes too, that secret has leaked.</summary>
public class SecrecyTests
{
    private static string Text(object? view) => JsonSerializer.Serialize(view, GameService.Json);

    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    public void Screens_never_reveal_secrets(int players)
    {
        for (var seed = 0; seed < 32; seed++)
        {
            var engine = Bots.NewEngine(players, seed, story: Bots.Content.Episodes[seed % 4].Id);
            var bots = new Bots(engine, new Random(seed));
            while (engine.State.Phase != Phase.Credits)
            {
                bots.Act();
                CheckTvAndInnocents(engine);
                Assert.Null(engine.Next());
            }
        }
    }

    [Theory]
    [InlineData(4)]
    [InlineData(9)]
    public void The_practice_round_never_reveals_secrets(int players)
    {
        for (var seed = 0; seed < 25; seed++)
        {
            var engine = Bots.NewEngine(players, seed);
            var bots = new Bots(engine, new Random(seed));
            Assert.Null(engine.StartTutorial());
            while (engine.State.Phase != Phase.TutorialEnd)
            {
                bots.Act();
                CheckTvAndInnocents(engine);
                Assert.Null(engine.Next());
            }
        }
    }

    private static void CheckTvAndInnocents(GameEngine engine)
    {
        var views = new ViewBuilder(engine);
        if (engine.State.TimerEndsAt != null)
        {
            engine.TogglePause();
        }
        var watchers = engine.State.Players.Where(p => p.Role != Role.Murderer).ToList();
        var tvBefore = Text(views.Tv());
        var before = watchers.ToDictionary(p => p, p => Text(views.ForPlayer(p)));

        foreach (var watcher in watchers.Append(null))
        {
            var saved = engine.State;
            var copy = JsonSerializer.Deserialize<GameState>(JsonSerializer.Serialize(saved, GameService.Json), GameService.Json)!;
            foreach (var other in copy.Players.Where(p => p.Id != watcher?.Id && !p.RoleIsPublic))
            {
                other.Role = other.Role == Role.Murderer ? Role.Contestant : Role.Murderer;
                other.Fragment = "changed";
                other.Notes.Add(new Note(1, "changed"));
                other.Night = other.Night == null ? null : new NightChoice("changed");
                other.VoteId = other.VoteId == null ? null : "changed";
                other.Message = other.Message == null ? null : new GhostMessage("changed", true);
                other.LastWords = other.LastWords == null ? null : [[1, 1]];
                other.AdvertVoteId = other.AdvertVoteId == null ? null : "changed";
                other.WantsToEnd = other.WantsToEnd == null ? null : !other.WantsToEnd;
                if (copy.Challenge != null)
                {
                    copy.Challenge.Private[other.Id] = "changed";
                }
            }
            copy.Clues = copy.Clues.Select(c => c with { Honest = !c.Honest, AuthorId = "changed" }).ToList();
            copy.EventIds = ["changed"];
            copy.Script = ["changed"];
            copy.NewMurdererRecruited = !copy.NewMurdererRecruited;
            copy.DecoyId = "changed";
            copy.CallerProtectsId = "changed";
            copy.CallerSmearsId = "changed";
            copy.Ballots = [];
            copy.Shares = copy.Shares.Select(s => s.PlayerId == watcher?.Id || s.Id == copy.NamedShareId ? s
                : s with { PlayerId = copy.Phase == Phase.Sharing ? s.PlayerId : "changed", Text = copy.Phase == Phase.Sharing ? "changed" : s.Text }).ToList();
            if (copy.Call is { } call && call.PlayerId != watcher?.Id)
            {
                (call.Kind, call.Text, call.TargetId) = (CallKind.Threat, "changed", "changed");
            }
            if (copy.LieTest is { Revealed: false } test && test.PlayerId != watcher?.Id)
            {
                test.Questions = test.Questions.Select(q => q with { Truth = !q.Truth }).ToList();
            }
            if (copy.Phase == Phase.Challenge)
            {
                copy.Challenge!.Code = new string('9', copy.Challenge.Code.Length);
                copy.Challenge.ChangedBox = 99;
                copy.Challenge.SafeWire = 99;
                copy.Challenge.Auditions = copy.Challenge.Auditions.ToDictionary(a => a.Key, a => a.Key == watcher?.Id ? a.Value : 1);
                if (engine.BombIsLive)
                {
                    copy.PausedSeconds = 1;
                    copy.Challenge.HolderId = copy.Challenge.HolderId == watcher?.Id ? watcher?.Id : "changed";
                }
                foreach (var id in copy.Challenge.Answers.Keys.Where(id => id != watcher?.Id).ToList())
                {
                    copy.Challenge.Answers[id] = ["changed"];
                }
            }
            if (copy.Phase == Phase.VoteReveal)
            {
                copy.RevealOrder = copy.RevealOrder.Select((v, i) => i < copy.RevealCount ? v : new CastVote("changed", "changed")).ToList();
            }
            if (copy.Phase == Phase.ChoiceReveal)
            {
                copy.Choices = copy.Choices.Select((c, i) => i < copy.RevealCount ? c : new FinalChoice("changed", true)).ToList();
            }

            if (copy.Phase == Phase.Morning)
            {
                copy.Footage.RemoveAll(f => f.Round == copy.Round);
                if (saved.VictimId != null)
                {
                    copy.Players.First(p => p.Id == saved.VictimId).LastWords = saved.Players.First(p => p.Id == saved.VictimId).LastWords;
                }
            }

            engine.State = copy;
            if (watcher == null)
            {
                Assert.Equal(tvBefore, Text(views.Tv()));
            }
            else
            {
                Assert.Equal(before[watcher], Text(views.ForPlayer(copy.Players.First(p => p.Id == watcher.Id))));
            }
            engine.State = saved;
        }
    }

    [Fact]
    public void The_night_victim_is_not_shown_before_morning()
    {
        var engine = Enumerable.Range(0, 50).Select(seed =>
        {
            var game = Bots.NewEngine(9, seed);
            new Bots(game, new Random(seed)).PlayUntil(() => game.State is { Phase: Phase.Ghosts, VictimId: not null } or { Phase: Phase.Credits });
            return game;
        }).First(game => game.State.Phase == Phase.Ghosts);
        var victim = engine.Find(engine.State.VictimId)!;
        var views = new ViewBuilder(engine);
        engine.TogglePause();
        var tv = Text(views.Tv());
        var phone = Text(views.ForPlayer(victim));
        engine.State.VictimId = null;
        Assert.Equal(tv, Text(views.Tv()));
        Assert.Equal(phone, Text(views.ForPlayer(victim)));
    }
}
