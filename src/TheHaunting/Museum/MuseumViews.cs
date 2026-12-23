using TheHaunting.Game;

namespace TheHaunting.Museum;

/// <summary>Builds what each screen may know. Who wrote what, and which answer is real, stay on the server until the TV gives them away.</summary>
public class MuseumViews(MuseumEngine engine)
{
    private MuseumState State => engine.State;

    public Dictionary<string, object?> Tv() => Public();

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
            .SelectMany(e => e.Drafts.OrderBy(d => d.Value.Id).Select(d => new { d.Value.Id, Question = e.Text, d.Value.Text, d.Value.Strokes, By = engine.Players.FirstOrDefault(p => p.Id == d.Key)?.Name, d.Value.IsTrue }));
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

    private bool IsWaitingFor(Player player) => State.Phase switch
    {
        MuseumPhase.Writing => !engine.HasFinishedWriting(player.Id),
        MuseumPhase.Guess => engine.CanGuess(player.Id) && !engine.Current!.Guesses.ContainsKey(player.Id),
        _ => false
    };

    private Dictionary<string, object?> Public()
    {
        var isWaitingPhase = State.Phase is MuseumPhase.Writing or MuseumPhase.Guess;
        var takingPart = State.Phase == MuseumPhase.Guess ? engine.Players.Where(p => engine.CanGuess(p.Id)).ToList() : engine.Players;
        return new Dictionary<string, object?>
        {
            ["game"] = "museum",
            ["phase"] = State.Phase,
            ["half"] = State.Half,
            ["tutorial"] = State.IsPractice ? new { Tip = Tip(), StillToCome } : null,
            ["paused"] = engine.IsPaused,
            ["players"] = engine.Players.Select(p => new { p.Id, p.Name, FullName = p.Name, Photo = PhotoOf(p), Alive = true }),
            ["timer"] = engine.HasTimer ? new { Seconds = engine.SecondsLeft, Paused = engine.IsPaused } : null,
            ["ready"] = isWaitingPhase ? new { Done = takingPart.Count(p => !IsWaitingFor(p)), Total = takingPart.Count } : null,
            ["readyIds"] = isWaitingPhase ? takingPart.Where(p => !IsWaitingFor(p)).Select(p => p.Id) : null,
            ["exhibit"] = State.Phase is MuseumPhase.Perform or MuseumPhase.Guess or MuseumPhase.Reveal ? ExhibitView(engine.Current!) : null,
            ["scores"] = State.Phase is MuseumPhase.Scores or MuseumPhase.Finish ? engine.Standings().Select(s => new { s.Player.Id, s.Player.Name, s.Score }) : null,
            ["statue"] = State.Phase == MuseumPhase.Statues && State.Statues.Count > 0 ? State.Statues[Math.Min(State.Shown, State.Statues.Count) - 1] : null,
            ["prizes"] = State.Phase == MuseumPhase.Finish ? State.Prizes.Where(p => engine.IsHere(p.PlayerId)) : null
        };
    }

    private object ExhibitView(Exhibit exhibit)
    {
        var shown = State.Phase == MuseumPhase.Reveal ? exhibit.RevealOrder.Take(State.Shown).ToList() : [];
        var inHalf = State.Exhibits.Where(e => e.Half == State.Half && !e.IsSkipped && engine.IsHere(e.PlayerId) && (e.IsFinished || e.Drafts.Values.Any(a => a.IsTrue))).ToList();
        var isAnonymous = exhibit.IsMystery && !engine.IsRevealed;
        return new
        {
            exhibit.Id,
            PlayerId = isAnonymous ? null : exhibit.PlayerId,
            Name = isAnonymous ? null : exhibit.Name,
            exhibit.IsMystery,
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
                    Authors = isShown ? a.AuthorIds.Select(NameOf).OfType<string>() : null,
                    Believers = isShown ? MuseumEngine.Believers(exhibit, a.Id).Where(engine.IsHere) : null
                };
            }),
            Latest = shown.LastOrDefault(),
            IsRevealed = engine.IsRevealed,
            Points = engine.IsRevealed ? MuseumEngine.Points(exhibit).Where(p => engine.IsHere(p.Key)).OrderByDescending(p => p.Value).Select(p => new { Id = p.Key, Name = NameOf(p.Key), Amount = p.Value }) : null
        };
    }

    private static readonly string[] StillToCome =
    [
        "Everyone goes on show twice, and writes two fakes each time",
        "Mystery exhibits, where you guess whose answer it is",
        "Dafter questions, some drawing and double points in the second half",
        "A statue of each of you, based on the fakes people believed"
    ];

    private string? Tip() => State.Phase switch
    {
        MuseumPhase.Welcome => "Everything you need will appear on your phone. Points don't count in the practice.",
        MuseumPhase.Writing => "Look at your phone. If it's about you, tell the truth. If it's about someone else, make it up.",
        MuseumPhase.Perform => $"{engine.Current!.Name} reads out every answer as if it's true. The rest of you, ask awkward questions.",
        MuseumPhase.Guess => "Pick the answer you think is real on your phone. You can change your mind until the reveal.",
        MuseumPhase.Reveal when engine.IsRevealed => "You score for spotting the real one, and for each person your fake fools.",
        MuseumPhase.Reveal => "The faces show who fell for each fake.",
        _ => null
    };

    private string? NameOf(string playerId) => engine.Players.FirstOrDefault(p => p.Id == playerId)?.Name;

    private static string? PhotoOf(Player player) => player.PhotoVersion > 0 ? $"/photo/{player.Id}?v={player.PhotoVersion}" : null;

    private string NextLabel() => State.Phase switch
    {
        MuseumPhase.PracticeOver when engine.Players.Count(p => !p.IsPretend) < MuseumEngine.MinPlayers => "Back to the main menu",
        MuseumPhase.PracticeOver => "Play the real game",
        MuseumPhase.Welcome => "Start writing",
        MuseumPhase.Writing => "Open the exhibits",
        MuseumPhase.Perform => "Start the guessing",
        MuseumPhase.Guess when engine.Current!.IsMystery => "Reveal who it is",
        MuseumPhase.Guess => "Reveal the answers",
        MuseumPhase.Reveal when !engine.IsRevealed && engine.Current!.IsMystery => "Skip to who it is",
        MuseumPhase.Reveal when !engine.IsRevealed => "Skip to the real answer",
        MuseumPhase.Reveal => "Next",
        MuseumPhase.Scores => "Start the second half",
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
        MuseumPhase.Writing => ["Second half, and everything is worth double.", "These haven't happened yet, so answer how you think you really would. A couple of you will be drawing."],
        MuseumPhase.Perform when engine.Players.Any(p => p.Id == engine.Current!.PlayerId && p.IsPretend) =>
        [
            $"Our next exhibit: {engine.Current!.Name}, who isn't real.",
            "In a real game they'd read these out as if they're all true, so read them out yourself."
        ],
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
        MuseumPhase.Scores => [$"That's half time, and {engine.Standings()[0].Player.Name} is out in front.", "The second half is worth double, so anyone can still win."],
        MuseumPhase.Statues => ["The museum has decided what to remember about you. All of it is wrong.", $"{State.Statues[State.Shown - 1].Name}. {State.Statues[State.Shown - 1].Note}"],
        _ => [$"The star attraction is {engine.Standings()[0].Player.Name}!", .. State.Prizes.Where(p => engine.IsHere(p.PlayerId)).Select(p => $"{p.Title}: {NameOf(p.PlayerId)}, who {p.Why}.")]
    };
}
