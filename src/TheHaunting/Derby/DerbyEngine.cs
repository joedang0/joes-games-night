using TheHaunting.Game;

namespace TheHaunting.Derby;

/// <summary>The rules of the derby: line up, race, and whoever crosses the line first wins. It knows nothing about the web, and players are borrowed from the lobby.</summary>
public class DerbyEngine(DerbyState state, Func<IReadOnlyList<Player>> roster, Random random, Func<DateTime>? clock = null)
{
    public const int MinPlayers = 2;
    private const int SmallestField = 6;

    // The TV counts the riders down, and slows right down as the winner crosses the line.
    public const double CountdownSeconds = 6;
    public const double SlowMotionLead = 0.9;
    public const double SlowMotionLength = 1.5;
    public const double SlowMotionRate = 0.25;
    private const double SlowMotionExtra = SlowMotionLength / SlowMotionRate - SlowMotionLength;

    private readonly Func<DateTime> now = clock ?? (() => DateTime.UtcNow);

    public DerbyState State { get; set; } = state;
    public Race Race => State.Race;
    public string Step => $"{State.Phase}:{Race.Number}";
    public IReadOnlyList<Player> Players => roster();

    public static DerbyEngine Start(Func<IReadOnlyList<Player>> roster, Random random, Func<DateTime>? clock = null)
    {
        var engine = new DerbyEngine(new DerbyState(), roster, random, clock);
        engine.LineUp(null);
        return engine;
    }

    /// <summary>One race on the pier with an explanation at each step. It's race 0, so the first real one is still race 1.</summary>
    public static DerbyEngine StartPractice(Func<IReadOnlyList<Player>> roster, Random random, Func<DateTime>? clock = null)
    {
        var engine = new DerbyEngine(new DerbyState { IsPractice = true, Race = new Race { Number = -1 } }, roster, random, clock);
        engine.LineUp("pier");
        return engine;
    }

    // ---------- Moving on ----------

    public string? Next()
    {
        switch (State.Phase)
        {
            case DerbyPhase.LineUp: StartRace(); break;
            case DerbyPhase.Race: Enter(DerbyPhase.Result, null); break;
            case DerbyPhase.Result:
                State.IsPractice = false;
                LineUp(null);
                break;
        }
        return null;
    }

    /// <summary>The race looks after itself once it has started. Returns true if something changed.</summary>
    public bool Tick()
    {
        if (State.Phase != DerbyPhase.Race || Elapsed < State.Limit)
        {
            return false;
        }
        Next();
        return true;
    }

    private void Enter(DerbyPhase phase, double? limit)
    {
        State.Phase = phase;
        State.Limit = limit;
        RestartClock();
    }

    // ---------- The clock ----------

    public bool IsPaused => State.RunningSince == null;

    public double Elapsed => State.Elapsed + (State.RunningSince is { } since ? (now() - since).TotalSeconds : 0);

    public void TogglePause()
    {
        if (IsPaused)
        {
            State.RunningSince = now();
        }
        else
        {
            Pause();
        }
    }

    public void Pause()
    {
        State.Elapsed = Elapsed;
        State.RunningSince = null;
    }

    /// <summary>After going back a step, that step starts again from the beginning.</summary>
    public void RestartClock()
    {
        State.Elapsed = 0;
        State.RunningSince = now();
    }

    // ---------- Lining up ----------

    /// <summary>Swaps the track before the race has started.</summary>
    public string? ChooseTrack(string trackId)
    {
        if (State.Phase != DerbyPhase.LineUp || Stable.Tracks.All(t => t.Id != trackId))
        {
            return "The race has already started.";
        }
        State.TracksUsed.Remove(Race.TrackId);
        Race.Number--;
        LineUp(trackId);
        return null;
    }

    private void LineUp(string? trackId)
    {
        if (State.TracksUsed.Count >= Stable.Tracks.Length)
        {
            State.TracksUsed = [Race.TrackId];
        }
        var track = trackId == null ? Pick(Stable.Tracks.Where(t => !State.TracksUsed.Contains(t.Id)).ToList()) : Stable.TrackOf(trackId);
        State.TracksUsed.Remove(track.Id);
        State.TracksUsed.Add(track.Id);
        State.Race = new Race
        {
            Number = Race.Number + 1,
            TrackId = track.Id,
            Mirrored = random.Next(2) == 0,
            Course = LayOut(track),
            Runners = Field(),
            Surprises = PlanSurprises()
        };
        Enter(DerbyPhase.LineUp, null);
    }

    private List<Stretch> LayOut(Track track)
    {
        var middle = track.Middle.ToArray();
        random.Shuffle(middle);
        List<Section> sections = [.. track.Start, .. middle, .. track.Finish];
        var scale = RaceSimulator.Length / sections.Sum(s => s.Length);
        var course = new List<Stretch>();
        var start = 0.0;
        foreach (var section in sections)
        {
            var end = section == sections[^1] ? RaceSimulator.Length : Math.Round(start + section.Length * scale);
            course.Add(new Stretch(section.Kind, section.Name, start, end, section.Speed));
            start = end;
        }
        return course;
    }

    private List<Runner> Field()
    {
        var riders = Players.Select(p => (PlayerId: (string?)p.Id, p.Name)).ToList();
        var lent = Stable.HouseRiders.Except(riders.Select(r => r.Name), StringComparer.OrdinalIgnoreCase).ToArray();
        random.Shuffle(lent);
        riders.AddRange(lent.Take(SmallestField - riders.Count).Select(name => ((string?)null, name)));
        var field = riders.ToArray();
        var form = Jokes.Form.ToArray();
        random.Shuffle(field);
        random.Shuffle(form);
        Look? ChosenBy(string? playerId) => playerId == null ? null : State.Looks.GetValueOrDefault(playerId);
        // Anyone who hasn't chosen gets something nobody else is riding.
        var spare = Stable.Mounts.Select(m => m.Id).Except(field.Select(r => ChosenBy(r.PlayerId)?.MountId)).ToArray();
        random.Shuffle(spare);
        var next = 0;
        return field.Select((rider, i) => (rider, i, look: ChosenBy(rider.PlayerId) ?? new Look(spare[next++ % spare.Length]!, Pick(Stable.Hats).Id, Pick(Stable.Dances).Id))).Select(x => new Runner
        {
            Id = GameState.NewId(),
            PlayerId = x.rider.PlayerId,
            Name = x.rider.Name,
            MountId = x.look.MountId,
            Hat = x.look.Hat,
            Dance = x.look.Dance,
            Form = form[x.i % form.Length]
        }).ToList();
    }

    private List<Surprise> PlanSurprises()
    {
        var kinds = Stable.Surprises.ToArray();
        random.Shuffle(kinds);
        return kinds.Select((kind, i) => new Surprise(kind, RaceSimulator.Length * (0.14 + i * 0.18 + random.NextDouble() * 0.12))).ToList();
    }

    /// <summary>A rider can change what they're riding, wearing or dancing until the race starts.</summary>
    public string? ChooseLook(Player player, Look look)
    {
        var runner = Race.Runners.FirstOrDefault(r => r.PlayerId == player.Id);
        if (State.Phase != DerbyPhase.LineUp || runner == null)
        {
            return "You can change that before the next race.";
        }
        if (Stable.Mounts.All(m => m.Id != look.MountId) || Stable.Hats.All(h => h.Id != look.Hat) || Stable.Dances.All(d => d.Id != look.Dance))
        {
            return "Pick one of the choices.";
        }
        State.Looks[player.Id] = look;
        (runner.MountId, runner.Hat, runner.Dance) = (look.MountId, look.Hat, look.Dance);
        return null;
    }

    public Runner? RunnerOf(string? runnerId) => Race.Runners.FirstOrDefault(r => r.Id == runnerId);

    public string NameOf(Runner runner) => Players.FirstOrDefault(p => p.Id == runner.PlayerId)?.Name ?? runner.Name;

    // ---------- The race ----------

    private void StartRace()
    {
        Race.Tracks = Race.Runners.Select(_ => new List<double> { 0 }).ToList();
        Continue(0);
        Enter(DerbyPhase.Race, FinishingTime());
    }

    private double FinishingTime() => CountdownSeconds + (Race.Tracks[0].Count - 1) * RaceSimulator.TickSeconds + SlowMotionExtra + 1.5;

    /// <summary>Decides everything from this tick onwards, keeping what has already happened.</summary>
    private void Continue(int tick)
    {
        Race.Incidents.RemoveAll(i => i.FromTick > tick);
        var outcome = RaceSimulator.Run(Race, Race.Tracks.Select(t => t[tick]).ToList(), tick, random);
        for (var i = 0; i < Race.Runners.Count; i++)
        {
            Race.Tracks[i].RemoveRange(tick, Race.Tracks[i].Count - tick);
            Race.Tracks[i].AddRange(outcome.Tracks[i].Select(p => Math.Round(p, 2)));
        }
        Race.Incidents.AddRange(outcome.Incidents);
        Race.FinishTimes = outcome.FinishTimes.ToList();
        Race.Order = outcome.Order.Select(i => Race.Runners[i].Id).ToList();
        Race.Replay = Race.Incidents
            .Where(i => i.Kind is "hit" or "banana" or "geese" or "gag" or "trip" && Race.Tracks[i.RunnerIndex][i.FromTick] < RaceSimulator.Length * 0.95)
            .OrderBy(i => i.Kind == "trip").ThenBy(_ => random.Next()).FirstOrDefault();
        Race.Awards = GiveAwards();
    }

    public double? WinningTime => Race.Order.Count == 0 ? null : Race.FinishTimes.Min();

    /// <summary>Where the TV has got to, in seconds of racing.</summary>
    public double RaceTime()
    {
        var time = Math.Max(0, Elapsed - CountdownSeconds);
        var slow = Math.Max(0, time - (WinningTime ?? double.MaxValue) + SlowMotionLead);
        return time - slow + Math.Min(slow * SlowMotionRate, SlowMotionLength) + Math.Max(0, slow - SlowMotionLength / SlowMotionRate);
    }

    public bool CanReleaseGeese
    {
        get
        {
            if (Race.GeeseReleased || IsPaused || State.Phase != DerbyPhase.Race)
            {
                return false;
            }
            var tick = GeeseTick();
            // Not in the last few strides, when the TV is already showing the finish.
            return tick < Race.Tracks[0].Count - 1 && Race.Tracks.Max(t => t[tick]) < RaceSimulator.Length * 0.88;
        }
    }

    private int GeeseTick() => (int)Math.Ceiling(RaceTime() / RaceSimulator.TickSeconds) + 3;

    /// <summary>The geese choose at random, so the host can't be accused of anything.</summary>
    public string? ReleaseGeese()
    {
        if (!CanReleaseGeese)
        {
            return "The geese aren't ready.";
        }
        var tick = GeeseTick();
        // Not even geese will go near a rocket or a flying saucer.
        var victims = Enumerable.Range(0, Race.Runners.Count)
            .Where(i => !Race.Incidents.Any(x => x.RunnerIndex == i && x.Kind is "ufo" or "rocket" && x.FromTick <= tick && x.ToTick > tick)).ToArray();
        random.Shuffle(victims);
        var chosen = victims.Take(random.Next(1, 4)).ToList();
        Race.GeeseReleased = true;
        Race.Incidents.RemoveAll(i => i.FromTick > tick);
        Race.Incidents.AddRange(chosen.Select(i => new Incident(i, tick, tick + random.Next(8, 13), "geese")));
        Continue(tick);
        State.Limit = FinishingTime();
        return null;
    }

    /// <summary>Two daft prizes, plus the wooden spoon for whoever came last.</summary>
    private List<Award> GiveAwards()
    {
        var leads = Enumerable.Range(4, Math.Max(0, (int)((WinningTime ?? 0) / RaceSimulator.TickSeconds) - 4)).GroupBy(LeaderAt).ToDictionary(g => g.Key, g => g.Count());
        int Count(int runner, string kind) => Race.Incidents.Count(i => i.RunnerIndex == runner && i.Kind == kind);
        List<(Func<int, double> Score, string Title)> prizes =
        [
            (i => Race.Runners[i].Id == Race.Order[0] ? 0 : leads.GetValueOrDefault(i) / 60.0, "Threw It All Away"),
            (i => Count(i, "hit") - 1, "Flattest Rider"),
            (i => Count(i, "geese"), "The Geese's Favourite"),
            (i => Count(i, "ufo"), "Best Abduction"),
            (i => Count(i, "banana"), "Services to Slapstick"),
            (i => Count(i, "deadend"), "Worst Sense of Direction"),
            (i => Count(i, "trip"), "Fell Off for No Reason"),
            (i => Count(i, "gag"), "Wrong Place, Wrong Time")
        ];
        List<Award> awards = [new Award(Race.Order[^1], "The Wooden Spoon")];
        foreach (var (score, title) in prizes.OrderBy(_ => random.Next()))
        {
            var best = Enumerable.Range(0, Race.Runners.Count).Where(i => awards.All(a => a.RunnerId != Race.Runners[i].Id)).MaxBy(score);
            if (awards.Count < 3 && score(best) > 0.4)
            {
                awards.Insert(0, new Award(Race.Runners[best].Id, title));
            }
        }
        return awards;
    }

    private int LeaderAt(int tick) => Enumerable.Range(0, Race.Runners.Count).MaxBy(i => Race.Tracks[i][tick]);

    private T Pick<T>(IReadOnlyList<T> items) => items[random.Next(items.Count)];
}
