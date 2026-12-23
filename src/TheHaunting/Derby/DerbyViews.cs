using TheHaunting.Game;

namespace TheHaunting.Derby;

/// <summary>Builds what each screen may know. The result stays off phones and the tablet until the TV has shown it.</summary>
public class DerbyViews(DerbyEngine engine)
{
    private DerbyState State => engine.State;
    private Race Race => engine.Race;
    private Track Track => Stable.TrackOf(Race.TrackId);

    public Dictionary<string, object?> Tv()
    {
        var view = Public();
        view["race"] = State.Phase == DerbyPhase.LineUp ? null : new
        {
            Race.Tracks,
            Incidents = Race.Incidents.Select(i => new { i.RunnerIndex, From = i.FromTick * RaceSimulator.TickSeconds, To = i.ToTick * RaceSimulator.TickSeconds, i.Kind }),
            Replay = Race.Replay is { } r ? new { r.RunnerIndex, From = r.FromTick * RaceSimulator.TickSeconds, r.Kind } : null,
            RaceSimulator.TickSeconds,
            engine.WinningTime
        };
        view["timing"] = new
        {
            engine.Elapsed,
            engine.IsPaused,
            Countdown = DerbyEngine.CountdownSeconds,
            DerbyEngine.SlowMotionLead,
            DerbyEngine.SlowMotionLength,
            DerbyEngine.SlowMotionRate
        };
        return view;
    }

    public Dictionary<string, object?> ForPlayer(Player player)
    {
        var view = Public();
        view["you"] = new { player.Id, player.RetakeRequested };
        view["choices"] = State.Phase == DerbyPhase.LineUp ? new { Stable.Mounts, Stable.Hats, Stable.Dances } : null;
        return view;
    }

    public Dictionary<string, object?> ForHost(IReadOnlySet<string> connectedIds, bool canGoBack)
    {
        var view = Public();
        view["script"] = Script();
        view["step"] = engine.Step;
        view["nextLabel"] = State.Phase switch
        {
            DerbyPhase.LineUp => "Start the race",
            DerbyPhase.Race => "Skip to the result",
            _ when State.IsPractice => engine.Players.Count >= DerbyEngine.MinPlayers ? "Start the real races" : "Back to the main menu",
            _ => "Next race"
        };
        view["canGoBack"] = canGoBack;
        view["geeseReleased"] = Race.GeeseReleased;
        view["tracks"] = Stable.Tracks.Select(t => new { t.Id, t.Name });
        view["allPlayers"] = engine.Players.Select(p => new
        {
            p.Id,
            Connected = connectedIds.Contains(p.Id),
            Waiting = false,
            HasPhoto = p.PhotoVersion > 0,
            p.RetakeRequested
        });
        return view;
    }

    private Dictionary<string, object?> Public()
    {
        var isOver = State.Phase == DerbyPhase.Result;
        return new Dictionary<string, object?>
        {
            ["game"] = "derby",
            ["phase"] = State.Phase,
            ["tutorial"] = State.IsPractice ? new { Tip = Tip() } : null,
            ["raceNumber"] = Race.Number,
            ["track"] = new { Track.Id, Track.Name, Track.Tagline, Race.Mirrored },
            ["courseLength"] = RaceSimulator.Length,
            ["course"] = Race.Course,
            ["runners"] = Race.Runners.Select(RunnerView),
            ["paused"] = engine.IsPaused,
            ["players"] = engine.Players.Select(p => new { p.Id, p.Name, FullName = p.Name, Photo = PhotoOf(p), Alive = true }),
            ["order"] = isOver ? Race.Order : null,
            ["awards"] = isOver ? Race.Awards : null,
            ["photoFinish"] = isOver && Race.FinishTimes.Order().Where(t => t != null).Take(2).ToList() is [{ } first, { } second] && second - first < 0.15
        };
    }

    private object RunnerView(Runner runner) => new
    {
        runner.Id,
        runner.PlayerId,
        Name = engine.NameOf(runner),
        Photo = PhotoOf(engine.Players.FirstOrDefault(p => p.Id == runner.PlayerId)),
        runner.MountId,
        Mount = Stable.MountOf(runner.MountId).Name,
        runner.Hat,
        runner.Dance,
        runner.Form
    };

    private static string? PhotoOf(Player? player) => player?.PhotoVersion > 0 ? $"/photo/{player.Id}?v={player.PhotoVersion}" : null;

    private string RunnerName(string runnerId) => engine.NameOf(engine.RunnerOf(runnerId)!);

    private string Tip() => State.Phase switch
    {
        DerbyPhase.LineUp => "Pick your ride, hat and victory dance on your phone. They're just for show.",
        DerbyPhase.Race => "Your riders race by themselves. Find your face, and shout!",
        _ => "Every race stands alone. First over the line wins, and you can change your ride before the next one."
    };

    private List<string> Script() => State.Phase switch
    {
        DerbyPhase.LineUp when State.IsPractice =>
        [
            "This is a practice race, so it doesn't count.",
            "On your phone, pick something to ride, a hat and a victory dance. Your face goes on top.",
            "You don't have to steer. Once we start, just watch the TV and shout.",
            "First over the line wins!"
        ],
        DerbyPhase.LineUp =>
        [
            $"Ladies and gentlemen, welcome to {Track.Name}!",
            Track.Tagline,
            $"Watch out for {GameEngine.JoinNames(Race.Course.Where(s => s.Kind != "straight").Take(4).Select(s => char.ToLowerInvariant(s.Name[0]) + s.Name[1..]))}.",
            "Riders, pick your ride, your hat and your victory dance on your phones.",
            "First over the line wins!"
        ],
        DerbyPhase.Race => ["They're racing! Shout as loudly as you like.", "If it's all going too smoothly, release the geese. You can do that once a race."],
        _ =>
        [
            $"{RunnerName(Race.Order[0])} wins!",
            $"{RunnerName(Race.Order[1])} was second, and {RunnerName(Race.Order[2])} third.",
            .. Race.Awards.Select(a => $"{a.Title} goes to {RunnerName(a.RunnerId)}."),
            .. State.IsPractice ? new[] { "That's all there is to it. There are ten tracks, and they only get dafter. Change your ride now if you like." } : []
        ]
    };
}
