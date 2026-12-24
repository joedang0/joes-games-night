using TheHaunting.Game;

namespace TheHaunting.Party;

public enum BingoPhase { Intro, Calling, Logan, Claim, Prize, Scores, Winner, PracticeOver }

public class BingoState : PartyState
{
    public BingoPhase Phase { get; set; }
    /// <summary>Which card of the night this is. Starts at 1.</summary>
    public int CardNumber { get; set; } = 1;
    /// <summary>Every ball in the order it will come out, and how many are out.</summary>
    public List<int> Balls { get; set; } = [];
    public int Called { get; set; }
    /// <summary>Which of its rhymes each number has this time.</summary>
    public Dictionary<int, string> Rhymes { get; set; } = [];
    public Dictionary<string, List<int>> Cards { get; set; } = [];
    /// <summary>The numbers each player has tapped.</summary>
    public Dictionary<string, List<int>> Tapped { get; set; } = [];
    /// <summary>The free number each player took while Logan had the ball.</summary>
    public Dictionary<string, int> Gifts { get; set; } = [];
    public int LoganAt { get; set; }
    public bool IsLineWon { get; set; }
    public List<string> WinnerIds { get; set; } = [];
    public List<string> ClaimedIds { get; set; } = [];
    public string Prize { get; set; } = "";
}

/// <summary>Bingo with nine numbers a card. Nobody has to be quick: a missed number waits to be tapped, and everybody who wins on the same ball shares the prize.</summary>
public partial class BingoGame(BingoState state, Func<IReadOnlyList<Player>> roster, GameHistory history, Random random, Func<DateTime>? clock = null)
    : PartyGame<BingoState>(state, roster, history, random, clock)
{
    public const string GameId = "bingo";
    public const int Fewest = 2;
    public const int CardsPerGame = 3;
    public const int Side = 3;
    public const int CardSize = Side * Side;
    public const int TapPoints = 10;
    public const int LinePoints = 100;
    public const int HousePoints = 200;
    /// <summary>What a phone sends for the big button.</summary>
    public const int Shout = 0;

    /// <summary>Three across and three down, as places on the card.</summary>
    private static readonly int[][] Lines = [.. Enumerable.Range(0, Side).Select(row => Enumerable.Range(0, Side).Select(i => row * Side + i).ToArray()), .. Enumerable.Range(0, Side).Select(column => Enumerable.Range(0, Side).Select(i => i * Side + column).ToArray())];

    public override string Id => GameId;
    public override int MinPlayers => Fewest;
    public override bool IsPracticeOver => State.Phase == BingoPhase.PracticeOver;
    public override string Step => $"{State.Phase}:{State.CardNumber}:{State.Called}:{State.IsLineWon}";

    public bool IsLastCard => State.CardNumber == CardsPerGame;
    private int Multiplier => IsLastCard ? 2 : 1;
    private IEnumerable<int> Out => State.Balls.Take(State.Called);

    public static BingoGame Start(Func<IReadOnlyList<Player>> roster, GameHistory history, Random random, Func<DateTime>? clock = null, bool isPractice = false)
    {
        var game = new BingoGame(new BingoState { IsPractice = isPractice }, roster, history, random, clock);
        game.DealCards();
        game.Enter(BingoPhase.Intro);
        return game;
    }

    private void Enter(BingoPhase phase)
    {
        State.Phase = phase;
        StartClock();
    }

    private void DealCards()
    {
        State.Balls = [.. BingoCalls.All.Select(c => c.Number)];
        Shuffle(State.Balls);
        State.Called = 0;
        State.Cards = Players.ToDictionary(p => p.Id, _ => DealCard());
        State.Tapped = Players.ToDictionary(p => p.Id, _ => new List<int>());
        State.Rhymes = BingoCalls.All.ToDictionary(c => c.Number, c => PickFresh(c.Rhymes, r => r));
        State.Gifts = [];
        State.IsLineWon = false;
        State.WinnerIds = [];
        State.ClaimedIds = [];
        State.LoganAt = State.IsPractice ? 2 : Random.Next(4, 9);
        if (State.IsPractice && Players.Count > 0)
        {
            // Somebody gets a line within a few balls, and it's a real player if there is one.
            var lucky = State.Cards[(Players.FirstOrDefault(p => !p.IsPretend) ?? Players[0]).Id];
            State.Balls = [.. State.Balls.OrderBy(b => lucky.Take(Side).Contains(b) ? 0 : 1)];
        }
    }

    /// <summary>In order, so numbers are easy to find.</summary>
    private List<int> DealCard()
    {
        var numbers = BingoCalls.All.Select(c => c.Number).ToList();
        Shuffle(numbers);
        return [.. numbers.Take(CardSize).Order()];
    }

    private void Shuffle(List<int> numbers)
    {
        var shuffled = numbers.ToArray();
        Random.Shuffle(shuffled);
        for (var i = 0; i < shuffled.Length; i++)
        {
            numbers[i] = shuffled[i];
        }
    }

    // ---------- Moving on ----------

    public override string? Next()
    {
        switch (State.Phase)
        {
            case BingoPhase.Intro:
                DealNewcomersIn();
                Enter(BingoPhase.Calling);
                break;
            case BingoPhase.Calling when State.Called == State.LoganAt && State.Gifts.Count == 0:
                Enter(BingoPhase.Logan);
                break;
            case BingoPhase.Calling:
                CallBall();
                break;
            case BingoPhase.Logan:
                EndLogan();
                break;
            case BingoPhase.Claim:
                foreach (var id in State.WinnerIds)
                {
                    TapEverything(id);
                }
                State.ClaimedIds = [.. State.WinnerIds];
                GivePrize();
                break;
            case BingoPhase.Prize:
                AfterPrize();
                break;
            case BingoPhase.Scores:
                State.CardNumber++;
                DealCards();
                Enter(BingoPhase.Calling);
                break;
            default:
                State = new BingoState();
                DealCards();
                Enter(BingoPhase.Intro);
                break;
        }
        return null;
    }

    /// <summary>Anyone who joined while the rules were being read still gets a card.</summary>
    private void DealNewcomersIn()
    {
        foreach (var player in Players.Where(p => !State.Cards.ContainsKey(p.Id)))
        {
            State.Cards[player.Id] = DealCard();
            State.Tapped[player.Id] = [];
        }
    }

    private void CallBall()
    {
        State.Called++;
        StartClock();
        LookForWinners();
    }

    private void EndLogan()
    {
        foreach (var player in Holders().Where(p => !State.Gifts.ContainsKey(p.Id)))
        {
            var free = Missing(player.Id);
            if (free.Count > 0)
            {
                TakeGift(player.Id, free[Random.Next(free.Count)]);
            }
        }
        Enter(BingoPhase.Calling);
        LookForWinners();
    }

    private void LookForWinners()
    {
        State.WinnerIds = [.. Holders().Where(HasWon).Select(p => p.Id)];
        State.ClaimedIds = [];
        if (State.WinnerIds.Count > 0)
        {
            State.Prize = PickFresh(BingoCalls.Prizes, p => p);
            Enter(BingoPhase.Claim);
        }
    }

    private void GivePrize()
    {
        foreach (var id in State.WinnerIds)
        {
            Award(id, (State.IsLineWon ? HousePoints : LinePoints) * Multiplier);
        }
        Enter(BingoPhase.Prize);
    }

    private void AfterPrize()
    {
        if (!State.IsLineWon)
        {
            State.IsLineWon = true;
            State.WinnerIds = [];
            Enter(State.IsPractice ? BingoPhase.PracticeOver : BingoPhase.Calling);
            return;
        }
        // Nobody loses points for being slow.
        foreach (var player in Holders())
        {
            TapEverything(player.Id);
        }
        Enter(IsLastCard ? BingoPhase.Winner : BingoPhase.Scores);
    }

    // ---------- Cards ----------

    /// <summary>People who join halfway through a card wait for the next one.</summary>
    private List<Player> Holders() => Players.Where(p => State.Cards.ContainsKey(p.Id)).ToList();

    /// <summary>Numbers that are out, or were free, whether or not they've been tapped yet.</summary>
    private bool IsCovered(string playerId, int number) => Out.Contains(number) || State.Gifts.GetValueOrDefault(playerId) == number;

    private List<int> Missing(string playerId) => State.Cards[playerId].Where(n => !IsCovered(playerId, n)).ToList();

    private List<int> Untapped(string playerId) => State.Cards[playerId].Where(n => IsCovered(playerId, n) && !State.Tapped[playerId].Contains(n)).ToList();

    private bool HasWon(Player player) => FewestToGo(player.Id, n => IsCovered(player.Id, n)) == 0;

    /// <summary>How many more numbers they need for whichever prize is next.</summary>
    private int FewestToGo(string playerId, Func<int, bool> isDone)
    {
        var card = State.Cards[playerId];
        return State.IsLineWon ? card.Count(n => !isDone(n)) : Lines.Min(line => line.Count(place => !isDone(card[place])));
    }

    private void TapEverything(string playerId)
    {
        foreach (var number in Untapped(playerId))
        {
            Mark(playerId, number);
        }
    }

    private void Mark(string playerId, int number)
    {
        State.Tapped[playerId].Add(number);
        Award(playerId, TapPoints);
    }

    private void TakeGift(string playerId, int number)
    {
        State.Gifts[playerId] = number;
        Mark(playerId, number);
    }

    public override string? Tap(Player player, int choice)
    {
        if (!State.Cards.TryGetValue(player.Id, out var card))
        {
            return "You'll get a card for the next game.";
        }
        if (choice == Shout)
        {
            return ShoutBingo(player);
        }
        if (!card.Contains(choice) || State.Tapped[player.Id].Contains(choice))
        {
            return null;
        }
        if (IsCovered(player.Id, choice))
        {
            Mark(player.Id, choice);
            return null;
        }
        if (State.Phase != BingoPhase.Logan)
        {
            return $"{choice} hasn't been called yet.";
        }
        if (State.Gifts.ContainsKey(player.Id))
        {
            return "You've had your free one.";
        }
        TakeGift(player.Id, choice);
        return null;
    }

    private string? ShoutBingo(Player player)
    {
        if (State.Phase != BingoPhase.Claim || !State.WinnerIds.Contains(player.Id))
        {
            return "Not yet. Keep going!";
        }
        TapEverything(player.Id);
        if (!State.ClaimedIds.Contains(player.Id))
        {
            State.ClaimedIds.Add(player.Id);
        }
        if (Players.Where(p => State.WinnerIds.Contains(p.Id)).All(p => State.ClaimedIds.Contains(p.Id)))
        {
            GivePrize();
        }
        return null;
    }

    public override bool PlayFor(Player pretend)
    {
        if (State.IsPaused || SecondsHere < 3 || !State.Cards.ContainsKey(pretend.Id))
        {
            return false;
        }
        if (Untapped(pretend.Id).FirstOrDefault() is var waiting and not 0)
        {
            return Tap(pretend, waiting) == null;
        }
        if (State.Phase == BingoPhase.Claim && State.WinnerIds.Contains(pretend.Id) && !State.ClaimedIds.Contains(pretend.Id))
        {
            return Tap(pretend, Shout) == null;
        }
        return State.Phase == BingoPhase.Logan && !State.Gifts.ContainsKey(pretend.Id) && Missing(pretend.Id) is { Count: > 0 } free && Tap(pretend, free[Random.Next(free.Count)]) == null;
    }
}
