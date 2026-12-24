using TheHaunting.Game;

namespace TheHaunting.Party;

public enum DockPhase { Intro, Choose, Drop, Scores, Winner, PracticeOver }

/// <summary>What sort of load it is. Logan's is an ordinary pair with him on one side.</summary>
public enum LoadKind { Pair, Logan, Cranes, Smuggler, Overboard, Final }

/// <summary>So many of one thing, hanging from a crane.</summary>
public class Load
{
    public string ThingId { get; set; } = "";
    public int Count { get; set; } = 1;
}

public class DockState : PartyState
{
    public DockPhase Phase { get; set; }
    /// <summary>Which load of the night this is. Starts at 1.</summary>
    public int Round { get; set; }
    public Load Left { get; set; } = new();
    public Load Right { get; set; } = new();
    /// <summary>Only when there are three cranes.</summary>
    public Load? Middle { get; set; }
    /// <summary>Only for the last one: how many of the left it takes to balance the right.</summary>
    public List<int>? Amounts { get; set; }
    /// <summary>What each round is, in order.</summary>
    public List<LoadKind> Kinds { get; set; } = [];
    /// <summary>The one person who knows the answer. What they tap is what they tell everybody else.</summary>
    public string? SmugglerId { get; set; }
    /// <summary>Everybody who has had a go at smuggling tonight.</summary>
    public List<string> PastSmugglers { get; set; } = [];
    /// <summary>In Man Overboard, which of the quick loads this is. Starts at 1.</summary>
    public int Heat { get; set; }
    /// <summary>In Man Overboard, who has gone in the sea.</summary>
    public List<string> Overboard { get; set; } = [];
    /// <summary>What each player got for this load, once the ship has settled.</summary>
    public Dictionary<string, int> Earned { get; set; } = [];
    /// <summary>Which side, or which of the amounts, each player tapped.</summary>
    public Dictionary<string, int> Choices { get; set; } = [];
    /// <summary>True once the ship has settled and the points have gone up.</summary>
    public bool IsSettled { get; set; }
}

/// <summary>Ridiculous loads, one ship. Everybody taps the heaviest, and there's no clock.</summary>
public partial class OverloadedGame(DockState state, Func<IReadOnlyList<Player>> roster, GameHistory history, Random random, Func<DateTime>? clock = null)
    : PartyGame<DockState>(state, roster, history, random, clock)
{
    public const string GameId = "overloaded";
    public const int Fewest = 2;
    public const int Rounds = 12;
    public const int PracticeRounds = 5;
    public const int Points = 100;
    public const int FinalPoints = 200;
    /// <summary>The most a smuggler can make, however many people they fool.</summary>
    public const int SmugglerLimit = 300;
    public const int Treasure = 300;
    public const int Heats = 3;
    /// <summary>How long the TV takes to act out the drop.</summary>
    public const double DropSeconds = 8;
    /// <summary>The same, for the quick loads in Man Overboard.</summary>
    public const double QuickDropSeconds = 5;

    public override string Id => GameId;
    public override int MinPlayers => Fewest;
    public override bool IsPracticeOver => State.Phase == DockPhase.PracticeOver;
    public override string Step => $"{State.Phase}:{State.Round}:{State.Heat}:{State.IsSettled}";

    public int TotalRounds => State.IsPractice ? PracticeRounds : Rounds;
    public bool IsLast => State.Round == TotalRounds;
    public LoadKind Kind => IsLast ? LoadKind.Final : State.Kinds.ElementAtOrDefault(State.Round - 1);

    /// <summary>Everything hanging over the ship, from left to right.</summary>
    public List<Load> Loads => State.Middle == null ? [State.Left, State.Right] : [State.Left, State.Middle, State.Right];

    /// <summary>The place of the heaviest load from left to right, or of the right amount.</summary>
    public int Correct => State.Amounts is { } amounts ? amounts.IndexOf(RightAmount) : Loads.IndexOf(Loads.MaxBy(Weigh)!);

    /// <summary>In Man Overboard, everybody who hasn't gone in the sea. Otherwise everybody.</summary>
    public List<Player> Aboard => Players.Where(p => !State.Overboard.Contains(p.Id)).ToList();

    /// <summary>True when there are no more quick loads to come in Man Overboard.</summary>
    public bool IsLastHeat => State.Heat >= Heats || State.IsSettled && Aboard.Count == 0;

    private double DropTime => Kind == LoadKind.Overboard ? QuickDropSeconds : DropSeconds;

    private int RightAmount => Cargo.Balance(Cargo.Find(State.Left.ThingId), Cargo.Find(State.Right.ThingId));

    public static double Weigh(Load load) => Cargo.Find(load.ThingId).Kilos * load.Count;

    public static OverloadedGame Start(Func<IReadOnlyList<Player>> roster, GameHistory history, Random random, Func<DateTime>? clock = null, bool isPractice = false)
    {
        var game = new OverloadedGame(new DockState { IsPractice = isPractice }, roster, history, random, clock);
        game.Begin();
        return game;
    }

    private void Begin()
    {
        State.Kinds = State.IsPractice ? [LoadKind.Logan, LoadKind.Cranes, LoadKind.Smuggler, LoadKind.Overboard] : RunningOrder();
        Enter(DockPhase.Intro);
    }

    /// <summary>An ordinary load to start, then something different every other time, with each kind coming up once in each half.</summary>
    private List<LoadKind> RunningOrder()
    {
        LoadKind[] special = [LoadKind.Cranes, LoadKind.Smuggler, LoadKind.Overboard];
        var early = special.OrderBy(_ => Random.Next()).ToList();
        var late = special.Where(k => k != early[^1]).OrderBy(_ => Random.Next()).ToList();
        late.Insert(Random.Next(1, 3), early[^1]);
        var kinds = new List<LoadKind> { LoadKind.Pair, early[0], LoadKind.Pair, early[1], LoadKind.Pair, early[2], LoadKind.Pair, late[0], LoadKind.Pair, late[1], late[2] };
        kinds[Random.Next(1, 4) * 2] = LoadKind.Logan;
        return kinds;
    }

    private void Enter(DockPhase phase)
    {
        State.Phase = phase;
        StartClock();
    }

    public override string? Next()
    {
        switch (State.Phase)
        {
            case DockPhase.Intro or DockPhase.Scores:
                LoadUp();
                break;
            case DockPhase.Choose:
                State.IsSettled = false;
                Enter(DockPhase.Drop);
                break;
            case DockPhase.Drop when !State.IsSettled:
                Settle();
                break;
            case DockPhase.Drop when Kind == LoadKind.Overboard && !IsLastHeat:
                State.Heat++;
                Hang();
                break;
            case DockPhase.Drop when IsLast:
                Enter(State.IsPractice ? DockPhase.PracticeOver : DockPhase.Winner);
                break;
            case DockPhase.Drop when State.Round % 4 == 0 && !State.IsPractice:
                Enter(DockPhase.Scores);
                break;
            case DockPhase.Drop:
                LoadUp();
                break;
            default:
                State = new DockState();
                Begin();
                break;
        }
        return null;
    }

    public override bool Tick()
    {
        if (State.Phase != DockPhase.Drop || State.IsSettled || State.IsPaused || SecondsHere < DropTime)
        {
            return false;
        }
        Settle();
        return true;
    }

    /// <summary>Swaps in something else to weigh. Nobody scores.</summary>
    public override string? Skip()
    {
        if (State.Phase != DockPhase.Choose)
        {
            return base.Skip();
        }
        if (Kind == LoadKind.Overboard)
        {
            Hang();
            return null;
        }
        State.Round--;
        LoadUp();
        return null;
    }

    private void Settle()
    {
        State.IsSettled = true;
        var right = Players.Where(p => p.Id != State.SmugglerId && State.Choices.TryGetValue(p.Id, out var choice) && choice == Correct).ToList();
        if (Kind == LoadKind.Overboard)
        {
            State.Overboard.AddRange(Aboard.Except(right).Select(p => p.Id));
            if (IsLastHeat)
            {
                Aboard.ForEach(p => Earn(p.Id, Share(Aboard.Count)));
            }
            return;
        }
        right.ForEach(p => Earn(p.Id, State.Amounts == null ? Points : FinalPoints));
        if (Fooled().Count > 0)
        {
            Earn(State.SmugglerId!, Math.Min(SmugglerLimit, Fooled().Count * Points));
        }
    }

    private static int Share(int count) => (int)Math.Round(Treasure / 10.0 / count) * 10;

    private void Earn(string playerId, int points)
    {
        State.Earned[playerId] = points;
        Award(playerId, points);
    }

    /// <summary>Everybody who got it wrong, as long as the smuggler said something.</summary>
    private List<Player> Fooled() => State.SmugglerId != null && State.Choices.ContainsKey(State.SmugglerId)
        ? Players.Where(p => p.Id != State.SmugglerId && State.Choices.TryGetValue(p.Id, out var choice) && choice != Correct).ToList()
        : [];

    private void LoadUp()
    {
        State.Round++;
        State.Overboard = [];
        State.Heat = Kind == LoadKind.Overboard ? 1 : 0;
        State.SmugglerId = null;
        if (Kind == LoadKind.Smuggler)
        {
            // Made-up players only get the job when there's nobody real to do it.
            State.SmugglerId = Players.OrderBy(p => State.PastSmugglers.Count(id => id == p.Id)).ThenBy(p => p.IsPretend).ThenBy(_ => Random.Next()).First().Id;
            State.PastSmugglers.Add(State.SmugglerId);
        }
        Hang();
    }

    /// <summary>Puts something new on the cranes.</summary>
    private void Hang()
    {
        State.Choices = [];
        State.Earned = [];
        State.IsSettled = false;
        State.Amounts = null;
        State.Middle = null;
        if (IsLast)
        {
            var (small, big) = PickFresh(Cargo.Finals, f => $"{f.Small}/{f.Big}");
            State.Left = new Load { ThingId = small };
            State.Right = new Load { ThingId = big };
            State.Amounts = Cargo.Guesses(RightAmount, Random);
        }
        else
        {
            var pair = PickFresh(Kind == LoadKind.Logan ? Cargo.LoganPairs : Cargo.Pairs, p => $"{p.One}/{p.Other}");
            var one = new Load { ThingId = pair.One, Count = pair.OneCount };
            var other = new Load { ThingId = pair.Other, Count = pair.OtherCount };
            (State.Left, State.Right) = Random.Next(2) == 0 ? (one, other) : (other, one);
            if (Kind == LoadKind.Cranes)
            {
                var places = new[] { one, other, new Load { ThingId = Cargo.Third(Weigh(one), Weigh(other), Random).Id } }.OrderBy(_ => Random.Next()).ToList();
                (State.Left, State.Middle, State.Right) = (places[0], places[1], places[2]);
            }
        }
        Enter(DockPhase.Choose);
    }

    public override string? Tap(Player player, int choice)
    {
        if (State.Phase != DockPhase.Choose)
        {
            return "Too late. It's already dropping!";
        }
        if (State.Overboard.Contains(player.Id))
        {
            return "You're in the sea! You're back on deck for the next load.";
        }
        if (choice < 0 || choice >= Options)
        {
            return null;
        }
        State.Choices[player.Id] = choice;
        return null;
    }

    public override bool PlayFor(Player pretend)
    {
        if (State.IsPaused || SecondsHere < 5 || !IsWaitingFor(pretend))
        {
            return false;
        }
        return Tap(pretend, Random.NextDouble() < 0.5 ? Correct : Random.Next(Options)) == null;
    }

    private int Options => State.Amounts?.Count ?? Loads.Count;
}
