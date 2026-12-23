namespace TheHaunting.Derby;

public enum DerbyPhase { LineUp, Race, Result }

/// <summary>Everything about the derby that is saved. The players themselves belong to the lobby.</summary>
public class DerbyState
{
    public DerbyPhase Phase { get; set; }
    /// <summary>The first race, with an explanation at each step. It ends when the next race lines up.</summary>
    public bool IsPractice { get; set; }
    public Race Race { get; set; } = new();
    /// <summary>Tracks already raced, so they all get a turn before any comes round again.</summary>
    public List<string> TracksUsed { get; set; } = [];
    /// <summary>What each player has chosen to ride, wear and dance, by player id. Kept from race to race.</summary>
    public Dictionary<string, Look> Looks { get; set; } = [];

    /// <summary>Seconds already counted in this phase, not including any since RunningSince.</summary>
    public double Elapsed { get; set; }
    /// <summary>Null while paused.</summary>
    public DateTime? RunningSince { get; set; }
    public double? Limit { get; set; }
}

public class Race
{
    public int Number { get; set; }
    public string TrackId { get; set; } = "pier";
    /// <summary>Turns every left into a right.</summary>
    public bool Mirrored { get; set; }
    public List<Stretch> Course { get; set; } = [];
    public List<Runner> Runners { get; set; } = [];
    public List<Surprise> Surprises { get; set; } = [];

    /// <summary>How far each runner has gone at every tick, in the same order as Runners.</summary>
    public List<List<double>> Tracks { get; set; } = [];
    public List<Incident> Incidents { get; set; } = [];
    /// <summary>The funniest crash, shown again in slow motion.</summary>
    public Incident? Replay { get; set; }
    public List<Award> Awards { get; set; } = [];
    public bool GeeseReleased { get; set; }
    public List<double?> FinishTimes { get; set; } = [];
    /// <summary>Runner ids, first to last. Empty until the race has started.</summary>
    public List<string> Order { get; set; } = [];
}

public record Stretch(string Kind, string Name, double Start, double End, double Speed)
{
    /// <summary>Where the boulders, beach balls and so on cross the road.</summary>
    public IEnumerable<double> Hazards => Kind == "hazard" ? [Start + (End - Start) * 0.3, Start + (End - Start) * 0.7] : [];
}

/// <param name="At">Goes off when the leader gets this far.</param>
public record Surprise(string Kind, double At);

public class Runner
{
    public string Id { get; set; } = "";
    /// <summary>Null for a rider lent by the house.</summary>
    public string? PlayerId { get; set; }
    public string Name { get; set; } = "";
    public string MountId { get; set; } = "";
    public string Hat { get; set; } = "cap";
    public string Dance { get; set; } = "hop";
    /// <summary>An unkind word about them, for the race card.</summary>
    public string Form { get; set; } = "";
}

/// <param name="Kind">hit, trip, boost, geese, rocket, banana, ufo, gag, shortcut or deadend.</param>
public record Incident(int RunnerIndex, int FromTick, int ToTick, string Kind);

public record Look(string MountId, string Hat, string Dance);

public record Award(string RunnerId, string Title);
