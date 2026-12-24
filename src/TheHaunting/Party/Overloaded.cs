using TheHaunting.Game;

namespace TheHaunting.Party;

public enum DockPhase { Intro, Choose, Drop, Scores, Winner, PracticeOver }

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
    /// <summary>Only for the last one: how many of the left it takes to balance the right.</summary>
    public List<int>? Amounts { get; set; }
    public int LoganRound { get; set; }
    /// <summary>Which side, or which of the amounts, each player tapped.</summary>
    public Dictionary<string, int> Choices { get; set; } = [];
    /// <summary>True once the ship has settled and the points have gone up.</summary>
    public bool IsSettled { get; set; }
}

/// <summary>Two ridiculous loads, one ship. Everybody taps the heavier side, and there's no clock.</summary>
public partial class OverloadedGame(DockState state, Func<IReadOnlyList<Player>> roster, GameHistory history, Random random, Func<DateTime>? clock = null)
    : PartyGame<DockState>(state, roster, history, random, clock)
{
    public const string GameId = "overloaded";
    public const int Fewest = 2;
    public const int Rounds = 12;
    public const int PracticeRounds = 3;
    public const int Points = 100;
    public const int FinalPoints = 200;
    /// <summary>How long the TV takes to act out the drop.</summary>
    public const double DropSeconds = 8;

    public override string Id => GameId;
    public override int MinPlayers => Fewest;
    public override bool IsPracticeOver => State.Phase == DockPhase.PracticeOver;
    public override string Step => $"{State.Phase}:{State.Round}:{State.IsSettled}";

    public int TotalRounds => State.IsPractice ? PracticeRounds : Rounds;
    public bool IsLast => State.Round == TotalRounds;
    public bool IsLogans => State.Round == State.LoganRound;

    /// <summary>The side that's heavier, or the place of the right amount.</summary>
    public int Correct => State.Amounts is { } amounts ? amounts.IndexOf(RightAmount) : Weigh(State.Left) > Weigh(State.Right) ? 0 : 1;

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
        State.LoganRound = State.IsPractice ? 2 : Random.Next(3, 9);
        Enter(DockPhase.Intro);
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
        if (State.Phase != DockPhase.Drop || State.IsSettled || State.IsPaused || SecondsHere < DropSeconds)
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
        State.Round--;
        LoadUp();
        return null;
    }

    private void Settle()
    {
        State.IsSettled = true;
        foreach (var (playerId, choice) in State.Choices)
        {
            if (choice == Correct)
            {
                Award(playerId, State.Amounts == null ? Points : FinalPoints);
            }
        }
    }

    private void LoadUp()
    {
        State.Round++;
        State.Choices = [];
        State.IsSettled = false;
        State.Amounts = null;
        if (IsLast)
        {
            var (small, big) = PickFresh(Cargo.Finals, f => $"{f.Small}/{f.Big}");
            State.Left = new Load { ThingId = small };
            State.Right = new Load { ThingId = big };
            State.Amounts = Cargo.Guesses(RightAmount, Random);
        }
        else
        {
            var pair = PickFresh(IsLogans ? Cargo.LoganPairs : Cargo.Pairs, p => $"{p.One}/{p.Other}");
            var one = new Load { ThingId = pair.One, Count = pair.OneCount };
            var other = new Load { ThingId = pair.Other, Count = pair.OtherCount };
            (State.Left, State.Right) = Random.Next(2) == 0 ? (one, other) : (other, one);
        }
        Enter(DockPhase.Choose);
    }

    public override string? Tap(Player player, int choice)
    {
        if (State.Phase != DockPhase.Choose)
        {
            return "Too late. It's already dropping!";
        }
        if (choice < 0 || choice >= (State.Amounts?.Count ?? 2))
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
        var options = State.Amounts?.Count ?? 2;
        return Tap(pretend, Random.NextDouble() < 0.5 ? Correct : Random.Next(options)) == null;
    }
}
