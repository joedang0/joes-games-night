using System.Text.Json;
using TheHaunting.Game;

namespace TheHaunting.Party;

/// <summary>What the service needs from a one-tap game. Everything a player can do is a single choice, sent as a number.</summary>
public interface IPartyGame
{
    string Id { get; }
    int MinPlayers { get; }
    /// <summary>Changes whenever the host moves on, so a double tap can't skip anything.</summary>
    string Step { get; }
    bool IsPracticeOver { get; }

    string? Next();
    string? Skip();
    string? Tap(Player player, int choice);
    /// <summary>Things that happen by themselves. Returns true if something changed.</summary>
    bool Tick();
    /// <summary>A made-up player has a go. Returns true if they did something.</summary>
    bool PlayFor(Player pretend);

    void TogglePause();
    void Pause();
    string Save();
    void Restore(string saved);

    Dictionary<string, object?> Tv();
    Dictionary<string, object?> ForHost(IReadOnlySet<string> connectedIds, bool canGoBack);
    Dictionary<string, object?> ForPlayer(Player player);
}

public abstract class PartyState
{
    /// <summary>A short go with explanations, which doesn't count.</summary>
    public bool IsPractice { get; set; }
    public bool IsPaused { get; set; }
    /// <summary>When this step began. Moved on after a pause.</summary>
    public DateTime Since { get; set; }
    public DateTime? PausedAt { get; set; }
    public Dictionary<string, int> Scores { get; set; } = [];
}

/// <summary>The parts Pop-up Bingo and Overloaded have in common. Players are borrowed from the lobby.</summary>
public abstract class PartyGame<TState>(TState state, Func<IReadOnlyList<Player>> roster, GameHistory history, Random random, Func<DateTime>? clock) : IPartyGame
    where TState : PartyState
{
    private readonly Func<DateTime> now = clock ?? (() => DateTime.UtcNow);

    public TState State { get; protected set; } = state;
    public IReadOnlyList<Player> Players => roster();
    protected Random Random => random;

    public abstract string Id { get; }
    public abstract int MinPlayers { get; }
    public abstract string Step { get; }
    public abstract bool IsPracticeOver { get; }
    public abstract string? Next();
    public abstract string? Tap(Player player, int choice);
    public abstract bool PlayFor(Player pretend);
    public virtual string? Skip() => "There's nothing to skip.";
    public virtual bool Tick() => false;

    // ---------- Time ----------

    protected double SecondsHere => ((State.PausedAt ?? now()) - State.Since).TotalSeconds;

    protected void StartClock()
    {
        State.Since = now();
        State.PausedAt = null;
        State.IsPaused = false;
    }

    public void TogglePause()
    {
        if (!State.IsPaused)
        {
            Pause();
            return;
        }
        State.Since += now() - State.PausedAt!.Value;
        State.PausedAt = null;
        State.IsPaused = false;
    }

    public void Pause()
    {
        State.PausedAt ??= now();
        State.IsPaused = true;
    }

    // ---------- Saving ----------

    public string Save() => JsonSerializer.Serialize(State, GameService.Json);

    public void Restore(string saved)
    {
        State = JsonSerializer.Deserialize<TState>(saved, GameService.Json)!;
        StartClock();
    }

    // ---------- Scores ----------

    public int ScoreOf(Player player) => State.Scores.GetValueOrDefault(player.Id);

    protected void Award(string playerId, int points) => State.Scores[playerId] = State.Scores.GetValueOrDefault(playerId) + points;

    /// <summary>Everybody level at the top wins together.</summary>
    protected List<Player> Champions() => Players.Count == 0 ? [] : Players.Where(p => ScoreOf(p) == Players.Max(ScoreOf)).ToList();

    protected static string Listed(IEnumerable<string> names)
    {
        var all = names.ToList();
        return all.Count switch { 0 => "Nobody", 1 => all[0], _ => $"{string.Join(", ", all[..^1])} and {all[^1]}" };
    }

    protected static string Listed(IEnumerable<Player> players) => Listed(players.Select(p => p.Name));

    /// <summary>Something that hasn't come up lately, remembered from one night to the next.</summary>
    protected T PickFresh<T>(IEnumerable<T> items, Func<T, string> name)
    {
        var used = new List<string>();
        var chosen = history.Pick(items, i => $"{Id}:{name(i)}", used, random);
        history.Uses[used[0]] = history.Uses.GetValueOrDefault(used[0]) + 1;
        return chosen;
    }

    // ---------- Screens ----------

    protected abstract void Describe(Dictionary<string, object?> view);
    protected abstract void DescribeForHost(Dictionary<string, object?> view);
    protected abstract object? TaskFor(Player player);
    protected abstract bool IsWaitingFor(Player player);
    protected abstract string? Tip();

    public Dictionary<string, object?> Tv()
    {
        var view = new Dictionary<string, object?>
        {
            ["game"] = Id,
            ["tutorial"] = State.IsPractice ? new { Tip = Tip() } : null,
            ["paused"] = State.IsPaused,
            ["players"] = Players.Select(p => new { p.Id, p.Name, FullName = p.Name, Photo = p.PhotoVersion > 0 ? $"/photo/{p.Id}?v={p.PhotoVersion}" : null, Alive = true, Score = ScoreOf(p) })
        };
        Describe(view);
        return view;
    }

    public Dictionary<string, object?> ForPlayer(Player player)
    {
        var view = Tv();
        view["you"] = new { player.Id, player.RetakeRequested };
        view["waiting"] = IsWaitingFor(player);
        view["task"] = TaskFor(player);
        return view;
    }

    public Dictionary<string, object?> ForHost(IReadOnlySet<string> connectedIds, bool canGoBack)
    {
        var view = Tv();
        view["step"] = Step;
        view["canGoBack"] = canGoBack;
        view["allPlayers"] = Players.Select(p => new { p.Id, Connected = connectedIds.Contains(p.Id), Waiting = IsWaitingFor(p), HasPhoto = p.PhotoVersion > 0, p.RetakeRequested });
        DescribeForHost(view);
        return view;
    }
}
