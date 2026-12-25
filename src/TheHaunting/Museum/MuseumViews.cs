using TheHaunting.Game;

namespace TheHaunting.Museum;

/// <summary>Builds what each screen may know. Who wrote what, and which answer is real, stay on the server until the TV gives them away.</summary>
public class MuseumViews(MuseumEngine engine)
{
    private MuseumState State => engine.State;

    public Dictionary<string, object?> Tv()
    {
        var view = Public();
        view["todo"] = Todo();
        return view;
    }

    public Dictionary<string, object?> ForPlayer(Player player)
    {
        var view = Public();
        view["you"] = new { player.Id, player.RetakeRequested };
        view["maxLetters"] = MuseumEngine.MaxLetters;
        view["tasks"] = State.Phase == MuseumPhase.Writing
            ? engine.TasksFor(player.Id).Select(e => new { e.Id, IsAboutYou = e.PlayerId == player.Id, e.Name, Question = e.PlayerId == player.Id ? e.ToThem : e.Text, e.IsDrawing, IsSecret = e.IsMystery, Sent = e.Drafts.GetValueOrDefault(player.Id)?.Id })
            : null;
        if (State.Phase is MuseumPhase.Perform or MuseumPhase.Guess && engine.Current is { } exhibit)
        {
            view["isYou"] = exhibit.PlayerId == player.Id;
            view["canGuess"] = engine.CanGuess(player.Id);
            view["guess"] = exhibit.Guesses.GetValueOrDefault(player.Id);
            view["yours"] = exhibit.Answers.FirstOrDefault(a => a.SuspectId == player.Id || !a.IsTrue && a.AuthorIds.Contains(player.Id))?.Id;
        }
        if (State.Phase == MuseumPhase.Sketch)
        {
            view["isYou"] = engine.Current!.PlayerId == player.Id;
            view["sent"] = engine.Current.Drafts.GetValueOrDefault(player.Id)?.Id;
        }
        if (State.Phase == MuseumPhase.Duel)
        {
            view["isYou"] = MuseumEngine.IsInPair(engine.Current!, player.Id);
            view["choice"] = engine.Current!.Choices.GetValueOrDefault(player.Id);
        }
        if (State.Phase == MuseumPhase.Value)
        {
            view["isYou"] = engine.Current!.PlayerId == player.Id;
            view["askedYou"] = engine.Current.ToThem;
            view["amount"] = engine.Current.Amounts.TryGetValue(player.Id, out var amount) ? amount : (int?)null;
        }
        if (State.Phase is MuseumPhase.Paint or MuseumPhase.Describe or MuseumPhase.Repaint)
        {
            view["restoring"] = engine.RestorationFor(player.Id) is not { } work ? null : new
            {
                work.Id,
                Subject = State.Phase == MuseumPhase.Paint ? work.ToThem : null,
                Strokes = State.Phase == MuseumPhase.Describe ? work.Original!.Strokes : null,
                Description = State.Phase == MuseumPhase.Repaint ? work.Description!.Text : null,
                Sent = engine.PieceNow(work)?.Id
            };
        }
        if (State.Phase == MuseumPhase.WorstVote)
        {
            view["canGuess"] = engine.CanJudge(player.Id);
            view["guess"] = State.WorstVotes.GetValueOrDefault(player.Id);
            view["yourWork"] = State.Restorations.Where(r => MuseumEngine.HadAHandIn(r, player.Id)).Select(r => r.Id);
        }
        if (State.Phase == MuseumPhase.Heist)
        {
            view["target"] = State.Targets.GetValueOrDefault(player.Id);
        }
        return view;
    }

    public Dictionary<string, object?> ForHost(IReadOnlySet<string> connectedIds, bool canGoBack)
    {
        var view = Public();
        view["script"] = Script();
        view["step"] = engine.Step;
        view["nextLabel"] = NextLabel();
        view["canGoBack"] = canGoBack;
        view["written"] = State.Exhibits.Where(e => e.Half == State.Half && !e.IsFinished && !e.IsSkipped && engine.IsHere(e.PlayerId) && !(State.Phase == MuseumPhase.Reveal && e == engine.Current))
            .SelectMany(e => e.Drafts.OrderBy(d => d.Value.Id).Select(d => new { d.Value.Id, Question = e.Text, d.Value.Text, d.Value.Strokes, By = engine.Players.FirstOrDefault(p => p.Id == d.Key)?.Name, IsTrue = (bool?)d.Value.IsTrue }))
            .Concat(HiddenRestorations().SelectMany(r => r.Pieces.Reverse().Select(p => new { p.Id, Question = r.Text, p.Text, p.Strokes, By = p.AuthorIds.Count == 0 ? "The museum" : NameOf(p.AuthorIds[0]), IsTrue = (bool?)null })));
        view["allPlayers"] = engine.Players.Select(p => new
        {
            p.Id,
            Connected = connectedIds.Contains(p.Id),
            Waiting = IsWaitingFor(p),
            HasPhoto = p.PhotoVersion > 0,
            p.RetakeRequested
        });
        return view;
    }

    /// <summary>Anything the room hasn't seen yet.</summary>
    private IEnumerable<Restoration> HiddenRestorations() => State.Phase switch
    {
        MuseumPhase.Paint or MuseumPhase.Describe or MuseumPhase.Repaint => State.Restorations,
        MuseumPhase.Unveil => State.Restorations.Skip(State.RestorationIndex + 1),
        _ => []
    };

    private bool IsWaitingFor(Player player) => State.Phase switch
    {
        MuseumPhase.Writing => !engine.HasFinishedWriting(player.Id),
        MuseumPhase.Sketch => !engine.Current!.Drafts.ContainsKey(player.Id),
        MuseumPhase.Duel => !engine.Current!.Choices.ContainsKey(player.Id),
        MuseumPhase.Value => !engine.Current!.Amounts.ContainsKey(player.Id),
        MuseumPhase.Paint or MuseumPhase.Describe or MuseumPhase.Repaint => engine.RestorationFor(player.Id) is { } work && engine.PieceNow(work) == null,
        MuseumPhase.WorstVote => engine.CanJudge(player.Id) && !State.WorstVotes.ContainsKey(player.Id),
        MuseumPhase.Heist => !State.Targets.ContainsKey(player.Id),
        MuseumPhase.Guess => engine.CanGuess(player.Id) && !engine.Current!.Guesses.ContainsKey(player.Id),
        _ => false
    };

    private Dictionary<string, object?> Public()
    {
        var isWaitingPhase = engine.HasTimer;
        var takingPart = State.Phase == MuseumPhase.Guess ? engine.Players.Where(p => engine.CanGuess(p.Id)).ToList() : engine.Players;
        return new Dictionary<string, object?>
        {
            ["game"] = "museum",
            ["phase"] = State.Phase,
            ["half"] = State.Half,
            ["tutorial"] = State.IsPractice ? new { StillToCome } : null,
            ["paused"] = engine.IsPaused,
            ["players"] = engine.Players.Select(p => new { p.Id, p.Name, FullName = p.Name, Photo = PhotoOf(p), Alive = true }),
            ["timer"] = engine.HasTimer ? new { Seconds = engine.SecondsLeft, Paused = engine.IsPaused } : null,
            ["ready"] = isWaitingPhase ? new { Done = takingPart.Count(p => !IsWaitingFor(p)), Total = takingPart.Count } : null,
            ["readyIds"] = isWaitingPhase ? takingPart.Where(p => !IsWaitingFor(p)).Select(p => p.Id) : null,
            ["exhibit"] = State.Phase is MuseumPhase.Perform or MuseumPhase.Sketch or MuseumPhase.Duel or MuseumPhase.Value or MuseumPhase.Guess or MuseumPhase.Reveal ? ExhibitView(engine.Current!) : null,
            ["scores"] = State.Phase is MuseumPhase.Scores or MuseumPhase.Heist or MuseumPhase.Finish ? engine.Standings().Select(s => new { s.Player.Id, s.Player.Name, s.Score }) : null,
            ["restoration"] = engine.Unveiled is { } unveiled ? new
            {
                Number = State.RestorationIndex + 1, Total = State.Restorations.Count, IsDone = engine.IsRestorationShown, Work = RestorationView(unveiled, State.Shown)
            } : null,
            ["worst"] = State.Phase is MuseumPhase.WorstVote ? State.Restorations.Select(r => RestorationView(r, MuseumEngine.RestorationSteps))
                : State.Phase is MuseumPhase.Worst ? engine.WorstRestorations().Select(r => RestorationView(r, MuseumEngine.RestorationSteps)) : null,
            ["worstPoints"] = State.Phase == MuseumPhase.Worst ? engine.RestorationPoints().Where(p => engine.IsHere(p.Key)).OrderByDescending(p => p.Value).Select(p => new { Id = p.Key, Name = NameOf(p.Key), Amount = p.Value }) : null,
            ["loot"] = MuseumEngine.Loot,
            ["heist"] = State.Phase == MuseumPhase.HeistReveal ? new { Robberies = State.Robberies.Take(State.Shown).Where(r => engine.IsHere(r.TargetId)), IsOver = engine.IsHeistOver } : null,
            ["statue"] = State.Phase == MuseumPhase.Statues && State.Statues.Count > 0 ? State.Statues[Math.Min(State.Shown, State.Statues.Count) - 1] : null,
            ["prizes"] = State.Phase == MuseumPhase.Finish ? State.Prizes.Where(p => engine.IsHere(p.PlayerId)) : null
        };
    }

    private object RestorationView(Restoration restoration, int shown) => new
    {
        restoration.Id, restoration.PlayerId, restoration.Name, Subject = restoration.Text,
        Original = restoration.Original!.Strokes,
        Description = shown > 1 ? restoration.Description!.Text : null,
        DescribedBy = shown > 1 ? restoration.Description!.AuthorIds.Select(AuthorName).FirstOrDefault() ?? "The museum" : null,
        Repainted = shown > 2 ? restoration.Repainted!.Strokes : null,
        RepaintedBy = shown > 2 ? restoration.Repainted!.AuthorIds.Select(AuthorName).First() : null,
        Voters = State.Phase == MuseumPhase.Worst ? engine.VotersFor(restoration).Where(engine.IsHere) : null
    };

    /// <summary>The guesses go up together when the valuation closes. The real number comes last.</summary>
    private object ValuationView(Exhibit exhibit, List<string> shown) => new
    {
        Guesses = State.Phase != MuseumPhase.Reveal ? null : exhibit.Amounts.Where(a => a.Key != exhibit.PlayerId).OrderBy(a => a.Value)
            .Select(a => new { Id = a.Key, Name = AuthorName(a.Key), Amount = a.Value, IsOut = shown.Contains(a.Key), IsNearest = engine.IsRevealed && MuseumEngine.Nearest(exhibit).Contains(a.Key) }),
        Real = engine.IsRevealed ? exhibit.Amounts[exhibit.PlayerId] : (int?)null
    };

    private object ExhibitView(Exhibit exhibit)
    {
        var shown = State.Phase == MuseumPhase.Reveal ? exhibit.RevealOrder.Take(State.Shown).ToList() : [];
        var inHalf = State.Exhibits.Where(e => e.Half == State.Half && !e.IsSkipped && engine.IsHere(e.PlayerId) && (e.IsFinished || e.IsSpecial || e.Drafts.Values.Any(a => a.IsTrue))).ToList();
        var isAnonymous = exhibit.IsMystery && !engine.IsRevealed;
        return new
        {
            exhibit.Id,
            PlayerId = isAnonymous ? null : exhibit.PlayerId,
            Name = isAnonymous ? null : exhibit.Name,
            exhibit.IsMystery,
            exhibit.IsForgery,
            Pair = exhibit.PartnerId == null ? null : new
            {
                People = new[] { new { Id = exhibit.PlayerId, exhibit.Name }, new { Id = exhibit.PartnerId, Name = exhibit.PartnerName! } }
                    .Select(p => new { p.Id, p.Name, Choice = shown.Contains(p.Id) ? exhibit.Choices[p.Id] : null }),
                IsMatch = engine.IsRevealed ? MuseumEngine.DoTheyMatch(exhibit) : (bool?)null,
                SaidMatch = engine.IsRevealed ? Bets(exhibit, MuseumEngine.Match) : null,
                SaidClash = engine.IsRevealed ? Bets(exhibit, MuseumEngine.Clash) : null
            },
            Valuation = exhibit.IsValuation ? ValuationView(exhibit, shown) : null,
            Clue = exhibit.IsMystery ? exhibit.Drafts.Values.FirstOrDefault()?.Text : null,
            Question = exhibit.Text,
            exhibit.IsDrawing,
            Number = inHalf.IndexOf(exhibit) + 1,
            Total = inHalf.Count,
            Answers = exhibit.Answers.Select(a =>
            {
                var isShown = shown.Contains(a.Id);
                return new
                {
                    a.Id, a.Text, a.Strokes, a.SuspectId,
                    IsTrue = isShown ? a.IsTrue : (bool?)null,
                    Authors = isShown ? a.AuthorIds.Select(AuthorName) : null,
                    MatchedBy = isShown ? a.MatchedByIds.Select(AuthorName) : null,
                    Believers = isShown ? MuseumEngine.Believers(exhibit, a.Id).Where(engine.IsHere) : null
                };
            }),
            IsNumberNext = exhibit.IsValuation && State.Phase == MuseumPhase.Reveal && State.Shown == exhibit.RevealOrder.Count - 1,
            Latest = shown.LastOrDefault(),
            IsRevealed = engine.IsRevealed,
            Points = engine.IsRevealed ? MuseumEngine.Points(exhibit).Where(p => engine.IsHere(p.Key)).OrderByDescending(p => p.Value).Select(p => new { Id = p.Key, Name = NameOf(p.Key), Amount = p.Value }) : null
        };
    }

    private IEnumerable<string> Bets(Exhibit exhibit, string choice) => exhibit.Choices.Where(c => c.Value == choice && engine.IsHere(c.Key)).Select(c => c.Key);

    private static readonly string[] StillToCome =
    [
        "More to write, and everyone goes on show",
        "Paintings from all of you to restore, and a vote on the worst one",
        "Mystery exhibits, where you guess whose answer it is",
        "Dafter questions, more drawing and double points in the second half",
        "A statue of each of you, based on the fakes people believed"
    ];

    private const string Phones = "phones";
    private const string Listen = "listen";
    private const string Watch = "watch";

    /// <param name="Who">Whose job it is. Null when it's everybody's.</param>
    private record Job(string? Who, string Text);

    /// <summary>What everyone should be doing right now, for the TV. The phones say it in their own words.</summary>
    private object? Todo()
    {
        var name = engine.Current?.Name ?? "";
        const string others = "Everyone else";
        (string Where, Job[] Jobs) todo = State.Phase switch
        {
            MuseumPhase.Welcome when State.IsPractice => (Listen, [new(null, "This is a practice, so points don't count.")]),
            MuseumPhase.Writing => (Phones, [new("If it's about you", "tell the truth."), new("If it's about somebody else", "make up an answer people will believe.")]),
            MuseumPhase.Perform => (Listen, [new(name, engine.Current!.IsDrawing ? "explain every drawing as if you did them all." : "read out every answer on your phone as if it's true."), new(others, "only one is real. Work out which. Don't tap yet.")]),
            MuseumPhase.Sketch => (Phones, [new(name, "draw yourself."), new(others, $"draw {name} from memory. Make it look like {name} drew it.")]),
            MuseumPhase.Duel => (Phones, [new($"{name} and {engine.Current!.PartnerName}", "answer in secret. Try to pick the same person."), new(others, "will they pick the same person? Tap yes or no.")]),
            MuseumPhase.Value => (Phones, [new(name, "type the real number."), new(others, "type your best guess. The nearest wins.")]),
            MuseumPhase.Guess when engine.Current!.IsMystery => (Phones, [new(null, "Tap the person you think wrote this."), new("If it's yours", "tap somebody else, and don't let on.")]),
            MuseumPhase.Guess when engine.Current!.IsForgery => (Phones, [new(null, $"Tap the drawing you think {name} did."), new(name, "say nothing.")]),
            MuseumPhase.Guess => (Phones, [new(null, $"Tap the answer you think is really {name}'s."), new(name, "say nothing.")]),
            MuseumPhase.Reveal when engine.IsRevealed => (Watch, State.IsPractice ? [new("Scoring", RevealScoring())] : []),
            MuseumPhase.Reveal when engine.Current!.PartnerId != null => (Watch, [new(null, "Did they pick the same person?")]),
            MuseumPhase.Reveal when engine.Current!.IsValuation => (Watch, [new(null, "The furthest guesses go first. The real number is last.")]),
            MuseumPhase.Reveal when engine.Current!.IsMystery => (Watch, [new(null, "People are ruled out one at a time.")]),
            MuseumPhase.Reveal => (Watch, [new(null, "The fakes go first. The real one is last.")]),
            MuseumPhase.Paint => (Phones, [new(null, "Paint what your phone asks for. No words or numbers.")]),
            MuseumPhase.Describe => (Phones, [new(null, "You've got somebody else's painting. Type what you think it is.")]),
            MuseumPhase.Repaint => (Phones, [new(null, "Paint the words on your phone. That's all you've got to go on.")]),
            MuseumPhase.WorstVote => (Phones, [new(null, "Tap the worst one. Whoever ruined it gets 50 points for each vote.")]),
            MuseumPhase.Heist => (Phones, [new(null, $"Tap one person to steal up to {MuseumEngine.Loot} points from."), new("If somebody else picks them too", "you both get nothing.")]),
            _ => (Watch, [])
        };
        return todo.Jobs.Length == 0 ? null : new { todo.Where, todo.Jobs };
    }

    private string RevealScoring() => engine.Current switch
    {
        { PartnerId: not null } => "the pair score if they match. Everyone else scores for guessing right.",
        { IsValuation: true } => "the nearest guess scores. Spot on is worth double.",
        _ => "you score for spotting the real one, and for each person your fake fools."
    };

    private string AuthorName(string playerId) => NameOf(playerId) ?? State.Names.GetValueOrDefault(playerId) ?? "someone who left";

    private string? NameOf(string playerId) => engine.Players.FirstOrDefault(p => p.Id == playerId)?.Name;

    private static string? PhotoOf(Player player) => player.PhotoVersion > 0 ? $"/photo/{player.Id}?v={player.PhotoVersion}" : null;

    private string NextLabel() => State.Phase switch
    {
        MuseumPhase.PracticeOver when engine.Players.Count(p => !p.IsPretend) < MuseumEngine.MinPlayers => "Back to the main menu",
        MuseumPhase.PracticeOver => "Play the real game",
        MuseumPhase.Welcome => "Start writing",
        MuseumPhase.Writing => "Open the exhibits",
        MuseumPhase.Perform => "Start the guessing",
        MuseumPhase.Sketch => "Hang the portraits",
        MuseumPhase.Duel => "Reveal their answers",
        MuseumPhase.Value => "Reveal the number",
        MuseumPhase.Paint => "Pass the paintings on",
        MuseumPhase.Describe => "Send them to be repainted",
        MuseumPhase.Repaint => "Unveil the paintings",
        MuseumPhase.Unveil when !engine.IsRestorationShown => "Skip to the restored one",
        MuseumPhase.Unveil when State.RestorationIndex + 1 < State.Restorations.Count => "Next painting",
        MuseumPhase.Unveil => "Vote for the worst",
        MuseumPhase.WorstVote => "Announce the worst one",
        MuseumPhase.Worst => State.IsPractice ? "Next" : "Start the second half",
        MuseumPhase.Reveal when !engine.IsRevealed && engine.Current!.IsValuation => "Skip to the real number",
        MuseumPhase.Heist => "Turn the lights back on",
        MuseumPhase.HeistReveal when !engine.IsHeistOver => "Skip to the end of the heist",
        MuseumPhase.HeistReveal => State.IsPractice ? "Finish the practice" : "See the statues",
        MuseumPhase.Reveal when !engine.IsRevealed && engine.Current!.PartnerId != null => "Skip to the result",
        MuseumPhase.Guess when engine.Current!.IsMystery => "Reveal who it is",
        MuseumPhase.Guess => "Reveal the answers",
        MuseumPhase.Reveal when !engine.IsRevealed && engine.Current!.IsMystery => "Skip to who it is",
        MuseumPhase.Reveal when !engine.IsRevealed => "Skip to the real answer",
        MuseumPhase.Reveal => "Next",
        MuseumPhase.Scores => engine.Players.Count >= MuseumEngine.MinPlayersForRestoration ? "Restore some paintings" : "Start the second half",
        MuseumPhase.Statues when State.Shown < State.Statues.Count => "Next statue",
        MuseumPhase.Statues => "Announce the winner",
        _ => "Play again"
    };

    private List<string> Script() => State.Phase switch
    {
        MuseumPhase.Welcome when State.IsPractice =>
        [
            "This is a quick practice, so nothing counts.",
            "The year is 2526, you're all in a museum, and somebody has mixed up the labels.",
            "Each of you will get one question on your phone. A few of you answer about yourselves, and the rest make something up about them."
        ],
        MuseumPhase.Writing when State.IsPractice => ["Phones out. If the question is about you, tell the truth.", "If it's about somebody else, invent an answer everyone will believe."],
        MuseumPhase.PracticeOver => ["That's how it works! The real game has more of everything.", "Any questions before we start?"],
        MuseumPhase.Welcome =>
        [
            "Welcome to the Museum of You. The year is 2526, and every one of you is an exhibit.",
            "Sadly, somebody has mixed up all the labels.",
            "On your phone, write one true answer about yourself, then two fake ones about other people. One of you will also get a secret question, so keep that to yourself.",
            "Then we'll walk round and try to spot which label is real. You score for spotting the truth, and for every person your fakes fool."
        ],
        MuseumPhase.Writing when State.Half == 1 => ["Phones out. The first one is about you, so tell the truth.", "The other two are about other people. Write something everyone will believe."],
        MuseumPhase.Writing => ["Second half, and everything is worth double.", State.Exhibits.Any(e => e.Half == 2 && e.IsDrawing && !e.IsForgery) ? "These haven't happened yet, so answer how you think you really would. A couple of you will be drawing." : "These haven't happened yet, so answer how you think you really would."],
        MuseumPhase.Perform when engine.Players.Any(p => p.Id == engine.Current!.PlayerId && p.IsPretend) =>
        [
            $"Our next exhibit: {engine.Current!.Name}, who isn't real.",
            "In a real game they'd read these out as if they're all true, so read them out yourself."
        ],
        MuseumPhase.Sketch =>
        [
            $"There's a forger in the building. Everybody draws {engine.Current!.Name}, from memory.",
            $"{engine.Current.Name}, draw yourself. You've got {(int)(State.Limit ?? 0)} seconds, and no names or writing."
        ],
        MuseumPhase.Duel =>
        [
            $"It's a double act: {engine.Current!.Name} and {engine.Current.PartnerName}. Stand up, and no conferring.",
            engine.Current.Text,
            "You two, choose in secret on your phones. You each score if you agree.",
            "Everyone else, bet on whether they'll match."
        ],
        MuseumPhase.Value =>
        [
            $"Time for a valuation. Our expert witness is {engine.Current!.Name}.",
            engine.Current.Text,
            $"{engine.Current.Name}, send the real number, and no fibbing. Everyone else, guess. The nearest wins."
        ],
        MuseumPhase.Reveal when engine.Current!.IsValuation => engine.IsRevealed
            ? [$"It's {engine.Current.Amounts[engine.Current.PlayerId]:N0}! {engine.Current.Name}, would you like to explain that?"]
            : ["Let's see how well you know each other. The worst guesses go first."],
        MuseumPhase.Paint =>
        [
            "Bad news. The museum's paintings need restoring, and we've hired you lot.",
            "First, paint something true about yourself on your phone. It tells you what. No words, no numbers."
        ],
        MuseumPhase.Describe => ["The labels have fallen off.", "You've each been handed somebody else's painting. Write down what you think it is."],
        MuseumPhase.Repaint => ["And now the paintings have been rained on. All we've got left is the labels.", "Paint a new one from the words on your phone. I'm sure it'll be fine."],
        MuseumPhase.Unveil when !engine.IsRestorationShown => [$"This one was by {engine.Unveiled!.Name}. {engine.Unveiled.Text}."],
        MuseumPhase.Unveil => [$"Good as new. {engine.Unveiled!.Name}, tell everyone what it was meant to be."],
        MuseumPhase.WorstVote => ["Which is the worst restoration in history? Vote on your phones.", "The two people who ruined it get 50 points a vote, so it's an honour really."],
        MuseumPhase.Worst => ["Beautiful. Nobody touch anything else.", "Take a bow, the pair of you."],
        MuseumPhase.Heist =>
        [
            "Somebody has turned the lights out, and the points are unguarded.",
            $"On your phone, choose one person to rob. If you're the only one there, you steal {MuseumEngine.Loot} points.",
            "If anyone else picks the same person, you bump into each other and get nothing."
        ],
        MuseumPhase.HeistReveal when !engine.IsHeistOver => ["The lights are back on. Let's see who had their hand in whose pocket."],
        MuseumPhase.HeistReveal when State.IsPractice => ["In the real game, this happens once, just before the end."],
        MuseumPhase.HeistReveal => ["That's everyone. Check your wallets.", "Now, the museum has something to show you."],
        MuseumPhase.Guess when engine.Current!.IsForgery => [$"One of these is {engine.Current.Name}'s own self-portrait. The rest are forgeries.", $"Which is the real one? {engine.Current.Name}, say nothing."],
        MuseumPhase.Reveal when engine.Current!.PartnerId != null => engine.IsRevealed
            ? [MuseumEngine.DoTheyMatch(engine.Current) ? "They agree! That's points for both of them." : "They don't agree. Discuss it at home."]
            : ["No going back now. Watch the TV."],
        MuseumPhase.Perform =>
        [
            $"Our next exhibit: {engine.Current!.Name}.",
            engine.Current.Text,
            engine.Current.IsDrawing ? $"{engine.Current.Name}, talk us through every drawing as if you did them all." : $"{engine.Current.Name}, read out every answer as if they're all true.",
            "Everyone else, ask awkward questions."
        ],
        MuseumPhase.Guess when engine.Current!.IsMystery =>
        [
            "This exhibit has lost its name. It's a real answer from somebody in this room.",
            engine.Current.Text,
            "Whose is it? If it's you, say nothing and pick somebody else."
        ],
        MuseumPhase.Guess => ["Which one is real? Time to choose.", $"{engine.Current!.Name}, keep a straight face. If everyone gets it right, you score nothing."],
        MuseumPhase.Reveal when !engine.IsRevealed => [engine.Current!.IsMystery ? "Watch the TV. We'll rule people out one at a time." : "Watch the TV. The fakes go first."],
        MuseumPhase.Reveal => [$"{engine.Current!.Name}, explain yourself."],
        MuseumPhase.Scores => [$"That's half time, and {engine.Standings()[0].Player.Name} is out in front.", engine.Players.Count >= MuseumEngine.MinPlayersForRestoration ? "The second half is worth double. But first, we've got some repairs to do." : "The second half is worth double, so anyone can still win."],
        MuseumPhase.Statues => ["The museum has decided what to remember about you. All of it is wrong.", $"{State.Statues[State.Shown - 1].Name}. {State.Statues[State.Shown - 1].Note}"],
        _ => [$"The star attraction is {engine.Standings()[0].Player.Name}!", .. State.Prizes.Where(p => engine.IsHere(p.PlayerId)).Select(p => $"{p.Title}: {NameOf(p.PlayerId)}, who {p.Why}.")]
    };
}
