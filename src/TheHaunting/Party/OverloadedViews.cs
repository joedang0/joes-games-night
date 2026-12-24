using TheHaunting.Game;

namespace TheHaunting.Party;

/// <summary>What each screen sees. The weights stay secret until the drop, and only the tablet knows who tapped what before then.</summary>
public partial class OverloadedGame
{
    protected override void Describe(Dictionary<string, object?> view)
    {
        var isLoaded = State.Phase is DockPhase.Choose or DockPhase.Drop;
        var isDropping = State.Phase == DockPhase.Drop;
        view["phase"] = State.Phase;
        view["number"] = State.Round;
        view["total"] = TotalRounds;
        view["kind"] = isLoaded ? Kind : null;
        view["isLogans"] = isLoaded && Kind == LoadKind.Logan;
        view["heat"] = isLoaded && State.Heat > 0 ? new { Number = State.Heat, Total = Heats, IsLast = IsLastHeat, State.Overboard } : null;
        view["smuggler"] = isLoaded && State.SmugglerId is { } id ? new { Id = id, Claim = State.Choices.TryGetValue(id, out var claim) ? claim : (int?)null } : null;
        view["dropSeconds"] = DropTime;
        view["isSettled"] = isDropping && State.IsSettled;
        view["left"] = isLoaded ? LoadView(State.Left, isDropping) : null;
        view["middle"] = isLoaded && State.Middle != null ? LoadView(State.Middle, isDropping) : null;
        view["right"] = isLoaded ? LoadView(State.Right, isDropping) : null;
        view["amounts"] = isLoaded ? State.Amounts : null;
        view["correct"] = isDropping ? Correct : null;
        view["fact"] = isDropping ? Fact() : null;
        view["ready"] = State.Phase == DockPhase.Choose ? new { Done = Players.Count(p => !IsWaitingFor(p) && !State.Overboard.Contains(p.Id)), Total = Players.Count(p => !State.Overboard.Contains(p.Id)) } : null;
        view["inIds"] = State.Phase == DockPhase.Choose ? Players.Where(p => !IsWaitingFor(p)).Select(p => p.Id) : null;
        view["choices"] = isDropping ? State.Choices.Where(c => c.Key != State.SmugglerId).ToDictionary() : null;
        view["earned"] = isDropping && State.IsSettled ? State.Earned : null;
        view["result"] = isDropping && State.IsSettled ? Result() : null;
        view["winnerIds"] = State.Phase == DockPhase.Winner ? Champions().Select(p => p.Id) : [];
    }

    private static object LoadView(Load load, bool isWeighed)
    {
        var thing = Cargo.Find(load.ThingId);
        return new { thing.Id, load.Count, Name = Cargo.Name(thing, load.Count), thing.Many, Weight = isWeighed ? Cargo.InWords(Weigh(load)) : null };
    }

    private string Fact()
    {
        var (small, big) = (Cargo.Find(State.Left.ThingId), Cargo.Find(State.Right.ThingId));
        if (State.Amounts != null)
        {
            return $"It takes about {RightAmount:N0} {small.Many} to balance {big.One}.";
        }
        if (State.Middle != null)
        {
            var heaviest = Loads[Correct];
            return $"{Capital(Cargo.Name(Cargo.Find(heaviest.ThingId), heaviest.Count))} {(heaviest.Count > 1 ? "weigh" : "weighs")} the most.";
        }
        var ratio = Math.Max(Weigh(State.Left), Weigh(State.Right)) / Math.Min(Weigh(State.Left), Weigh(State.Right));
        var heavier = Correct == 0 ? State.Left : State.Right;
        var isMany = heavier.Count > 1;
        return $"{Capital(Cargo.Name(Cargo.Find(heavier.ThingId), heavier.Count))} {(isMany ? "weigh" : "weighs")} {(ratio < 1.75 ? "about one and a half times as much" : ratio < 2.5 ? "about twice as much" : $"about {ratio:N0} times as much")}.";
    }

    /// <summary>How the special ones turned out. Null for an ordinary load.</summary>
    private string? Result()
    {
        if (State.SmugglerId != null)
        {
            var smuggler = Players.FirstOrDefault(p => p.Id == State.SmugglerId)?.Name ?? "The smuggler";
            var fooled = Fooled();
            return !State.Choices.TryGetValue(State.SmugglerId, out var claim) ? $"{smuggler} never said a word."
                : $"{smuggler} {(claim == Correct ? "told the truth" : "was lying")}, and fooled {(fooled.Count == 0 ? "nobody" : Listed(fooled))}!";
        }
        if (State.Heat == 0)
        {
            return null;
        }
        return Aboard.Count == 0 ? "Everybody's in the sea, so Logan keeps the treasure!"
            : !IsLastHeat ? $"Still aboard: {(Aboard.Count == Players.Count ? "everybody" : Listed(Aboard))}"
            : Aboard.Count == 1 ? $"{Aboard[0].Name} gets the whole treasure!" : $"{Listed(Aboard)} share the treasure!";
    }

    private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    protected override bool IsWaitingFor(Player player) => State.Phase == DockPhase.Choose && !State.Choices.ContainsKey(player.Id) && !State.Overboard.Contains(player.Id);

    protected override object? TaskFor(Player player) => State.Phase is not (DockPhase.Choose or DockPhase.Drop) ? null : (object)new
    {
        Choice = State.Choices.TryGetValue(player.Id, out var choice) ? choice : (int?)null,
        IsSmuggler = player.Id == State.SmugglerId,
        // Only ever sent to the smuggler's own phone.
        Secret = player.Id == State.SmugglerId ? Correct : (int?)null,
        IsOut = State.Overboard.Contains(player.Id),
        Earned = State.Earned.GetValueOrDefault(player.Id),
        IsRight = State.IsSettled ? State.Choices.TryGetValue(player.Id, out var mine) && mine == Correct : (bool?)null
    };

    protected override void DescribeForHost(Dictionary<string, object?> view)
    {
        view["script"] = Script();
        view["canSkip"] = State.Phase == DockPhase.Choose;
        view["nextLabel"] = State.Phase switch
        {
            DockPhase.Intro => State.IsPractice ? "Start the practice" : "Start loading",
            DockPhase.Choose => "Drop them!",
            DockPhase.Drop when !State.IsSettled => "Show the result",
            DockPhase.Drop when State.Heat > 0 && !IsLastHeat => "Next quick load",
            DockPhase.Drop when IsLast => State.IsPractice ? "Finish the practice" : "Crown the winner",
            DockPhase.Drop when State.Round % 4 == 0 && !State.IsPractice => "Show the scores",
            DockPhase.Drop or DockPhase.Scores => State.Round + 1 == TotalRounds ? "The last load" : "Next load",
            DockPhase.PracticeOver when Players.Count(p => !p.IsPretend) < MinPlayers => "Back to the main menu",
            DockPhase.PracticeOver => "Play the real game",
            _ => "Play again"
        };
        view["answer"] = State.Phase != DockPhase.Choose ? null
            : State.Amounts != null ? $"About {RightAmount:N0}"
            : $"{(State.Middle != null && Correct == 1 ? "Middle" : Correct == 0 ? "Left" : "Right")}. {Capital(string.Join(". ", Loads.Select(l => Capital(LoadLine(l)))))}.";
    }

    private static string LoadLine(Load load) => $"{Cargo.Name(Cargo.Find(load.ThingId), load.Count)}: {Cargo.InWords(Weigh(load))}";

    private List<string> Script()
    {
        var isLoaded = State.Phase is DockPhase.Choose or DockPhase.Drop;
        var left = isLoaded ? Cargo.Name(Cargo.Find(State.Left.ThingId), State.Left.Count) : "";
        var right = isLoaded ? Cargo.Name(Cargo.Find(State.Right.ThingId), State.Right.Count) : "";
        switch (State.Phase)
        {
            case DockPhase.Intro when State.IsPractice:
                return ["Evening, sailors. This is only a practice, so nothing counts.", "Tap whatever you think is heaviest."];
            case DockPhase.Intro:
                return
                [
                    "Evening, sailors. I'm the harbour master, and this is the good ship Wobbly Bottom.",
                    "I've got two cranes, no paperwork and some very odd cargo. Every load, tap whatever you think is heaviest.",
                    "Get it right and you stay on deck. Get it wrong and you're going for a swim."
                ];
            case DockPhase.Choose when State.Amounts != null:
                return [$"Last load of the night, and it's worth {FinalPoints} points.", $"How many {Cargo.Find(State.Left.ThingId).Many} would it take to balance {right}?"];
            case DockPhase.Choose when Kind == LoadKind.Cranes:
                return ["We've hired another crane. I don't know who's driving it.", $"Which is the heaviest: {left}, {Cargo.Name(Cargo.Find(State.Middle!.ThingId), State.Middle.Count)}, or {right}?"];
            case DockPhase.Choose when Kind == LoadKind.Smuggler:
                return
                [
                    $"There's a smuggler aboard! {Players.FirstOrDefault(p => p.Id == State.SmugglerId)?.Name ?? "Somebody"} has seen the paperwork and knows the answer.",
                    $"What's heavier: {left}, or {right}? They'll tell you, but they might be lying.",
                    $"They get {Points} points for everybody who's wrong, up to {SmugglerLimit}. So ask them some awkward questions."
                ];
            case DockPhase.Choose when State.Heat == 1:
                return [$"Man Overboard! {Heats} quick loads. Get one wrong and you're in the sea until it's over.", $"Whoever's still aboard at the end shares {Treasure} points of treasure.", $"First one. What's heavier: {left}, or {right}?"];
            case DockPhase.Choose when State.Heat > 1:
                return [State.Heat == Heats ? "Last one, for the treasure!" : "Quick, the next one!", $"What's heavier: {left}, or {right}?"];
            case DockPhase.Choose when Kind == LoadKind.Logan:
                return ["Who let the dog on the crane?", $"What's heavier: {left}, or {right}?"];
            case DockPhase.Choose:
                return [$"What's heavier: {left}, or {right}?", "Take your time. I'm paid by the hour."];
            case DockPhase.Drop when !State.IsSettled:
                return ["Let go!"];
            case DockPhase.Drop when Result() is { } result:
                return [Fact(), result];
            case DockPhase.Drop:
                var swimmers = Players.Where(p => State.Choices.TryGetValue(p.Id, out var choice) && choice != Correct).ToList();
                return [Fact(), swimmers.Count == 0 ? "Nobody's wet. How disappointing." : $"Man overboard! That's {Listed(swimmers)}."];
            case DockPhase.Scores:
                return [$"{Listed(Champions())} {(Champions().Count == 1 ? "is" : "are")} top of the crew.", $"{TotalRounds - State.Round} loads to go. Somebody mop the deck."];
            case DockPhase.PracticeOver:
                return [$"That's all there is to it! The real thing has {Rounds} loads.", "Any questions before we cast off?"];
            default:
                return [$"All ashore! Tonight's new captain, with {(Champions().Count == 0 ? 0 : ScoreOf(Champions()[0]))} points: {Listed(Champions())}!", "The rest of you can start looking for the piano."];
        }
    }

    protected override string? Tip() => State.Phase switch
    {
        DockPhase.Intro => "Things hang over the ship. Tap the one you think is heaviest. Points don't count in the practice.",
        DockPhase.Choose when State.Amounts != null => "The last one is different. Pick how many it would take to balance the scales. It's worth double.",
        DockPhase.Choose when Kind == LoadKind.Cranes => "Sometimes there are three. Pick the heaviest one.",
        DockPhase.Choose when Kind == LoadKind.Smuggler => "The smuggler's phone shows the answer. They tell you what to pick, but they score if you get it wrong.",
        DockPhase.Choose when Kind == LoadKind.Overboard => $"{Heats} quick loads. One wrong answer and you're in the sea. Whoever's left shares {Treasure} points.",
        DockPhase.Choose => "Tap left or right on your phone. You can change your mind until they drop, and there's no clock.",
        DockPhase.Drop when State.IsSettled && Kind == LoadKind.Smuggler => $"The smuggler gets {Points} for everybody who was wrong, up to {SmugglerLimit}.",
        DockPhase.Drop when State.IsSettled && Kind == LoadKind.Overboard => IsLastHeat ? "Everybody's back on deck for the next load." : "If you're in the sea, you can still shout advice.",
        DockPhase.Drop when State.IsSettled => "If you got it right, you stay on deck and score. If not, you're in the sea.",
        _ => null
    };
}
