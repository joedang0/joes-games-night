using TheHaunting.Game;

namespace TheHaunting.Party;

/// <summary>What each screen sees. The next number is only ever sent to the tablet.</summary>
public partial class BingoGame
{
    private BingoCall? Latest => State.Called == 0 ? null : BingoCalls.All.First(c => c.Number == State.Balls[State.Called - 1]);

    private bool IsPlaying => State.Phase is BingoPhase.Calling or BingoPhase.Logan or BingoPhase.Claim or BingoPhase.Prize;

    protected override void Describe(Dictionary<string, object?> view)
    {
        view["phase"] = State.Phase;
        view["card"] = new { Number = State.CardNumber, Total = CardsPerGame, IsDouble = IsLastCard };
        view["number"] = $"{State.CardNumber}.{State.Called}";
        view["prizeFor"] = State.IsLineWon ? "house" : "line";
        view["ball"] = Latest is { } call && IsPlaying ? new { call.Number, call.Picture, Rhyme = State.Rhymes[call.Number] } : null;
        view["called"] = IsPlaying ? Out : [];
        view["boards"] = Holders().Select(p => new
        {
            p.Id,
            Tapped = State.Cards[p.Id].Select(n => State.Tapped[p.Id].Contains(n)),
            ToGo = IsPlaying ? FewestToGo(p.Id, n => State.Tapped[p.Id].Contains(n)) : (int?)null
        });
        view["ready"] = State.Phase == BingoPhase.Logan ? new { Done = Holders().Count(p => !IsWaitingFor(p)), Total = Holders().Count } : null;
        // The TV only says that somebody has won until they've shouted.
        view["winnerIds"] = State.Phase == BingoPhase.Prize ? State.WinnerIds : State.Phase == BingoPhase.Winner ? Champions().Select(p => p.Id) : [];
        view["winning"] = State.Phase is BingoPhase.Claim or BingoPhase.Prize ? State.WinnerIds.Count : 0;
        view["prize"] = State.Phase == BingoPhase.Prize ? State.Prize : null;
        view["points"] = (State.IsLineWon ? HousePoints : LinePoints) * Multiplier;
    }

    protected override bool IsWaitingFor(Player player) => State.Cards.ContainsKey(player.Id) && State.Phase switch
    {
        BingoPhase.Logan => !State.Gifts.ContainsKey(player.Id) && Missing(player.Id).Count > 0,
        BingoPhase.Claim => State.WinnerIds.Contains(player.Id) && !State.ClaimedIds.Contains(player.Id),
        _ => false
    };

    protected override object? TaskFor(Player player) => !State.Cards.TryGetValue(player.Id, out var card) ? null : new
    {
        Numbers = card.Select(n => new
        {
            Number = n,
            IsTapped = State.Tapped[player.Id].Contains(n),
            IsGlowing = !State.Tapped[player.Id].Contains(n) && IsCovered(player.Id, n)
        }),
        HasFree = State.Phase == BingoPhase.Logan && !State.Gifts.ContainsKey(player.Id),
        HasWon = State.Phase == BingoPhase.Claim && State.WinnerIds.Contains(player.Id) && !State.ClaimedIds.Contains(player.Id)
    };

    protected override void DescribeForHost(Dictionary<string, object?> view)
    {
        view["script"] = Script();
        view["nextLabel"] = State.Phase switch
        {
            BingoPhase.Intro => State.IsPractice ? "Start the practice" : "Eyes down",
            BingoPhase.Calling when IsLoganDue => "Pull the lever... again",
            BingoPhase.Calling => "Pull the lever",
            BingoPhase.Logan => "Get the ball back",
            BingoPhase.Claim => "Shout it for them",
            BingoPhase.Prize when State.IsPractice && !State.IsLineWon => "Finish the practice",
            BingoPhase.Prize when !State.IsLineWon => "Play on for the full house",
            BingoPhase.Prize => IsLastCard ? "Crown the winner" : "Show the scores",
            BingoPhase.Scores => "Deal the next card",
            BingoPhase.PracticeOver when Players.Count(p => !p.IsPretend) < MinPlayers => "Back to the main menu",
            BingoPhase.PracticeOver => "Play the real game",
            _ => "Play again"
        };
        view["nextBall"] = State.Phase == BingoPhase.Calling && !IsLoganDue && State.Called < State.Balls.Count ? State.Balls[State.Called] : null;
    }

    private bool IsLoganDue => State.Called == State.LoganAt && State.Gifts.Count == 0;

    private string Missed()
    {
        var slow = Holders().Where(p => Untapped(p.Id).Count > 0).ToList();
        return slow.Count == 0 ? "" : $"{Listed(slow)} still {(slow.Count == 1 ? "has" : "have")} a number to tap.";
    }

    private List<string> Script()
    {
        switch (State.Phase)
        {
            case BingoPhase.Intro when State.IsPractice:
                return ["Welcome to the Paper Theatre! This is just a practice, so nothing counts.", "When your number pops up, tap it. That's the whole game."];
            case BingoPhase.Intro:
                return
                [
                    "Ladies and gentlemen, welcome to the Paper Theatre, where every number is a star!",
                    "You've each got a card with nine numbers. When one pops up on stage, tap it. If you miss it, don't worry, it'll wait for you.",
                    "Three in a row wins a prize, across or down. Fill your whole card and you win a bigger one. Eyes down!"
                ];
            case BingoPhase.Calling when IsLoganDue:
                return ["And the next number is...", "Hang on. Has anybody seen the dog?"];
            case BingoPhase.Calling when State.Called < State.Balls.Count:
                return new[] { State.Called == 0 ? "Eyes down for the first one!" : Missed(), $"{State.Rhymes[State.Balls[State.Called]]}, number..." }.Where(s => s != "").ToList();
            case BingoPhase.Logan:
                return ["Logan! Drop it! That's not a tennis ball!", "While I sort this out, everybody tap any number you like. It's yours for free."];
            case BingoPhase.Claim:
                return [State.IsLineWon ? "Wait! Somebody's got a full house!" : "Stop the show! Somebody's got a line!", "Check your cards. If it's you, press that big button!"];
            case BingoPhase.Prize:
                return [$"Bingo! It's {Listed(Players.Where(p => State.WinnerIds.Contains(p.Id)))}!", $"You've won {(State.IsLineWon ? HousePoints : LinePoints) * Multiplier} points and {State.Prize}."];
            case BingoPhase.Scores:
                return [$"{Listed(Champions())} {(Champions().Count == 1 ? "is" : "are")} out in front.", State.CardNumber + 1 == CardsPerGame ? "One more card to go, and it's the big one. All the prizes are doubled!" : "Fresh cards all round. Everybody ready?"];
            case BingoPhase.PracticeOver:
                return ["That's how it works! In the real game you carry on for a full house, and there are three cards."];
            default:
                return [$"Tonight's star of the show, with {Champions().FirstOrDefault() switch { { } p => ScoreOf(p), _ => 0 }} points: {Listed(Champions())}!", "Take a bow. Mind the scenery."];
        }
    }

    protected override string? Tip() => State.Phase switch
    {
        BingoPhase.Intro => "Everyone's phone has a card with nine numbers. Points don't count in the practice.",
        BingoPhase.Calling => "If your number pops up, it glows on your phone. Tap it. There's no hurry.",
        BingoPhase.Logan => "When Logan steals a ball, everyone gets one number for free. Tap any you like.",
        BingoPhase.Claim => "Three in a row, across or down, is a line. A big BINGO button appears on the winner's phone.",
        BingoPhase.Prize => "If two people win on the same ball, they both get the prize.",
        _ => null
    };
}
