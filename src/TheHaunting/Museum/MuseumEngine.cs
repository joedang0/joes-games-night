using TheHaunting.Game;

namespace TheHaunting.Museum;

/// <summary>The rules of the museum: everyone writes one true answer about themselves and two fakes about other people, then guesses which are real. It knows nothing about the web, and players are borrowed from the lobby.</summary>
public partial class MuseumEngine(MuseumState state, Func<IReadOnlyList<Player>> roster, GameHistory history, Random random, Func<DateTime>? clock = null)
{
    public const int MinPlayers = 3;
    public const int MaxLetters = 70;
    /// <summary>With fewer, there would hardly be anyone left to suspect.</summary>
    public const int MinPlayersForMystery = 4;
    /// <summary>A double act needs people left over to bet on it.</summary>
    public const int MinPlayersForDoubleAct = 4;
    /// <summary>From here up there are enough ordinary exhibits to swap some for both special rounds.</summary>
    public const int MinPlayersForBothSpecials = 8;
    public const int Loot = 300;
    public const string Match = "match";
    public const string Clash = "clash";
    private const int FakesEach = 2;

    private const double WritingSeconds = 180;
    private const double GuessSeconds = 30;
    private const double MysterySeconds = 40;
    private const double SketchSeconds = 45;
    private const double ForgerySeconds = 45;
    private const double DuelSeconds = 30;
    private const double ValueSeconds = 40;
    private const double HeistSeconds = 30;
    public const int MaxAmount = 999_999;
    /// <summary>In a valuation's reveal order, after everybody whose guess was further out.</summary>
    private const string TheRealNumber = "real";
    private const double RobberySeconds = 3.5;
    private const double StatueSeconds = 11;

    private readonly Func<DateTime> now = clock ?? (() => DateTime.UtcNow);

    public MuseumState State { get; set; } = state;
    public IReadOnlyList<Player> Players => roster();
    public Exhibit? Current => State.Exhibits.FirstOrDefault(e => e.Id == State.CurrentId);
    public string Step => $"{State.Phase}:{State.Half}:{State.CurrentId}:{(State.Phase == MuseumPhase.Statues ? State.Shown : IsRevealed || IsHeistOver || IsRestorationShown)}:{State.RestorationIndex}";

    public static MuseumEngine Start(Func<IReadOnlyList<Player>> roster, GameHistory history, Random random, Func<DateTime>? clock = null, bool isPractice = false)
    {
        var engine = new MuseumEngine(new MuseumState { IsPractice = isPractice }, roster, history, random, clock);
        engine.Enter(MuseumPhase.Welcome, null);
        return engine;
    }

    // ---------- Moving on ----------

    public string? Next()
    {
        switch (State.Phase)
        {
            case MuseumPhase.Welcome when State.IsPractice: BeginPractice(); break;
            case MuseumPhase.Welcome: BeginWriting(1); break;
            case MuseumPhase.Writing: return OpenExhibits();
            case MuseumPhase.Sketch: return HangPortraits();
            case MuseumPhase.Duel: return BeginDuelReveal();
            case MuseumPhase.Value: return BeginValuationReveal();
            case MuseumPhase.Heist: BeginHeistReveal(); break;
            case MuseumPhase.HeistReveal when !IsHeistOver: ShowRobbery(State.Robberies.Count); break;
            case MuseumPhase.HeistReveal: FinishHeist(); break;
            case MuseumPhase.Perform: Enter(MuseumPhase.Guess, GuessSeconds); break;
            case MuseumPhase.Guess: BeginReveal(); break;
            case MuseumPhase.Reveal when !IsRevealed: FinishReveal(); break;
            case MuseumPhase.Reveal: ShowNextExhibit(); break;
            case MuseumPhase.Scores:
                if (!BeginRestoration())
                {
                    BeginWriting(2);
                }
                break;
            case MuseumPhase.Paint: return BeginDescribing();
            case MuseumPhase.Describe: BeginRepainting(); break;
            case MuseumPhase.Repaint: return BeginUnveiling();
            case MuseumPhase.Unveil when !IsRestorationShown: ShowRestoration(RestorationSteps); break;
            case MuseumPhase.Unveil: NextUnveiling(); break;
            case MuseumPhase.WorstVote: JudgeRestorations(); break;
            case MuseumPhase.Worst: FinishRestoration(); break;
            case MuseumPhase.Statues when State.Shown < State.Statues.Count: ShowStatue(State.Shown + 1); break;
            case MuseumPhase.Statues: Finish(); break;
            case MuseumPhase.Finish or MuseumPhase.PracticeOver:
                State = new MuseumState();
                Enter(MuseumPhase.Welcome, null);
                break;
        }
        return null;
    }

    /// <summary>Reveals and the statue tour run by themselves. Returns true if something changed.</summary>
    public bool Tick()
    {
        // Writing and guessing wait for the host, however long they've had.
        if (IsPaused || State.Limit == null || Elapsed < State.Limit)
        {
            return false;
        }
        if (State.Phase == MuseumPhase.Statues && State.Shown < State.Statues.Count)
        {
            ShowStatue(State.Shown + 1);
            return true;
        }
        if (State.Phase == MuseumPhase.Reveal && !IsRevealed)
        {
            RevealOne();
            return true;
        }
        if (State.Phase == MuseumPhase.HeistReveal && !IsHeistOver)
        {
            ShowRobbery(State.Shown + 1);
            return true;
        }
        if (State.Phase == MuseumPhase.Unveil && !IsRestorationShown)
        {
            ShowRestoration(State.Shown + 1);
            return true;
        }
        return false;
    }

    private void Enter(MuseumPhase phase, double? limit)
    {
        State.Phase = phase;
        State.Limit = limit;
        RestartClock();
    }

    // ---------- The clock ----------

    public bool IsPaused => State.RunningSince == null;

    public double Elapsed => State.Elapsed + (State.RunningSince is { } since ? (now() - since).TotalSeconds : 0);

    public bool HasTimer => State.Phase is MuseumPhase.Writing or MuseumPhase.Sketch or MuseumPhase.Duel or MuseumPhase.Guess or MuseumPhase.Heist
        or MuseumPhase.Value or MuseumPhase.Paint or MuseumPhase.Describe or MuseumPhase.Repaint or MuseumPhase.WorstVote;

    public double SecondsLeft => Math.Max(0, (State.Limit ?? 0) - Elapsed);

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

    public void AddTime(int seconds)
    {
        if (HasTimer)
        {
            State.Limit = Math.Max(State.Limit ?? 0, Elapsed) + seconds;
        }
    }

    public void RestartClock()
    {
        State.Elapsed = 0;
        State.RunningSince = now();
    }

    // ---------- Writing ----------

    /// <summary>One, two or three people go on show, and everybody else writes a fake about one of them, so there's only one thing each to write.</summary>
    private void BeginPractice()
    {
        var people = Players.ToArray();
        random.Shuffle(people);
        var starCount = people.Length <= 4 ? 1 : people.Length <= 8 ? 2 : 3;
        var fakers = people.Skip(starCount).ToList();
        var used = new List<string>();
        for (var i = 0; i < starCount; i++)
        {
            State.Exhibits.Add(MakeExhibit(people[i], 1, history.Pick(Questions.Facts, q => "museum:" + q.Text, used, random), false,
                fakers.Where((_, n) => n % starCount == i).Select(p => p.Id)));
        }
        State.Exhibits.Add(MakeValuation(people[starCount], 1, used));
        State.Exhibits.Add(MakeForgery(people[^1], 1));
        if (people.Length >= MinPlayersForDoubleAct)
        {
            State.Exhibits.Add(MakeDoubleAct(people[^2], people[^3], 1, used));
        }
        MarkUsed(used);
        Enter(MuseumPhase.Writing, WritingSeconds);
    }

    private Exhibit MakeExhibit(Player star, int half, Question question, bool isDrawing, IEnumerable<string> fakers)
    {
        var stock = question.Stock.ToArray();
        random.Shuffle(stock);
        return new Exhibit
        {
            Id = GameState.NewId(),
            PlayerId = star.Id,
            Name = star.Name,
            Half = half,
            ToThem = question.ToThem,
            Text = question.About(star.Name),
            IsDrawing = isDrawing,
            Stock = [.. stock],
            Fakers = fakers.ToList()
        };
    }

    private void MarkUsed(List<string> used)
    {
        foreach (var key in used)
        {
            history.Uses[key] = history.Uses.GetValueOrDefault(key) + 1;
        }
    }

    private void BeginWriting(int half)
    {
        State.Half = half;
        State.CurrentId = null;
        var stars = Players.ToArray();
        random.Shuffle(stars);
        var used = new List<string>();
        var special = MakeSpecial(half, stars, used);
        var valuation = half == 1 ? MakeValuation(stars.First(s => special == null || !IsInPair(special, s.Id) && special.PlayerId != s.Id), half, used) : null;
        // Bigger groups have plenty of ordinary exhibits, so the special ones replace theirs.
        var excused = new[] { special, valuation }.OfType<Exhibit>().Where(e => stars.Length >= 6 || e.IsForgery).SelectMany(e => new[] { e.PlayerId, e.PartnerId }).ToList();
        var sketches = half == 1 || stars.Length < 4 || special?.IsForgery == true ? 0 : 2;
        for (var i = 0; i < stars.Length; i++)
        {
            if (excused.Contains(stars[i].Id))
            {
                continue;
            }
            var isDrawing = sketches-- > 0;
            var pool = isDrawing ? Questions.Sketches : half == 1 ? Questions.Facts : Questions.WhatIfs;
            var question = history.Pick(pool, q => "museum:" + q.Text, used, random);
            State.Exhibits.Add(MakeExhibit(stars[i], half, question, isDrawing, Enumerable.Range(1, FakesEach).Select(n => stars[(i + n) % stars.Length].Id)));
        }
        Exhibit? mystery = null;
        if (stars.Length >= MinPlayersForMystery)
        {
            // Somebody different each half. Only they know they've been asked.
            var star = stars.OrderBy(s => State.Exhibits.Any(e => e.IsMystery && e.PlayerId == s.Id)).ThenBy(_ => random.Next()).First();
            var question = history.Pick(half == 1 ? Questions.Facts : Questions.WhatIfs, q => "museum:" + q.Text, used, random);
            mystery = new Exhibit { Id = GameState.NewId(), PlayerId = star.Id, Name = star.Name, Half = half, ToThem = question.ToThem, Text = question.About("this person"), IsMystery = true };
        }
        MarkUsed(used);
        // The drawings are more fun once everyone has warmed up.
        var newOnes = State.Exhibits.Where(e => e.Half == half).ToArray();
        State.Exhibits.RemoveAll(e => e.Half == half);
        random.Shuffle(newOnes);
        State.Exhibits.AddRange(newOnes);
        if (mystery != null)
        {
            State.Exhibits.Insert(State.Exhibits.Count - newOnes.Length / 2, mystery);
        }
        if (special != null)
        {
            State.Exhibits.Insert(State.Exhibits.Count - newOnes.Length / 4, special);
        }
        if (valuation != null)
        {
            // Quick and easy, so it goes in early.
            State.Exhibits.Insert(Math.Min(2, newOnes.Length), valuation);
        }
        Enter(MuseumPhase.Writing, WritingSeconds);
    }

    /// <summary>A double act or a forgery. Big groups get one in each half, and everyone else takes turns between them from one game to the next.</summary>
    private Exhibit? MakeSpecial(int half, Player[] stars, List<string> used)
    {
        var hasBoth = stars.Length >= MinPlayersForBothSpecials;
        if (half == 1 && !hasBoth)
        {
            return null;
        }
        string[] kinds = stars.Length < MinPlayersForDoubleAct || hasBoth && half == 2 ? ["forgery"] : hasBoth ? ["double"] : ["forgery", "double"];
        // Whoever had a special turn in the first half has an ordinary one in the second.
        var fresh = stars.Where(s => State.Exhibits.All(e => !e.IsSpecial || e.PlayerId != s.Id && e.PartnerId != s.Id)).ToList();
        var star = fresh[0];
        if (history.Pick(kinds, k => "museum-round:" + k, used, random) == "forgery")
        {
            return MakeForgery(star, half);
        }
        return MakeDoubleAct(star, stars[(Array.IndexOf(stars, star) + stars.Length / 2) % stars.Length], half, used);
    }

    private static Exhibit MakeForgery(Player star, int half) =>
        new() { Id = GameState.NewId(), PlayerId = star.Id, Name = star.Name, Half = half, Text = $"What does {star.Name} look like?", IsDrawing = true, IsForgery = true };

    private Exhibit MakeValuation(Player star, int half, List<string> used)
    {
        var question = history.Pick(Questions.Numbers, q => "museum:" + q.Text, used, random);
        return new Exhibit { Id = GameState.NewId(), PlayerId = star.Id, Name = star.Name, Half = half, ToThem = question.ToThem, Text = question.About(star.Name), IsValuation = true };
    }

    private Exhibit MakeDoubleAct(Player star, Player partner, int half, List<string> used) => new()
    {
        Id = GameState.NewId(), PlayerId = star.Id, Name = star.Name, PartnerId = partner.Id, PartnerName = partner.Name, Half = half,
        Text = history.Pick(Questions.Pairs, q => "museum:" + q, used, random)
    };

    /// <summary>What one player has been asked to write: the truth about themselves first, then their fakes, then possibly a secret.</summary>
    public IEnumerable<Exhibit> TasksFor(string playerId) => State.Exhibits
        .Where(e => e.Half == State.Half && !e.IsSpecial && IsHere(e.PlayerId) && (e.PlayerId == playerId || e.Fakers.Contains(playerId)))
        .OrderBy(e => e.IsMystery ? 2 : e.PlayerId == playerId ? 0 : 1);

    public bool IsHere(string playerId) => Players.Any(p => p.Id == playerId);

    public string? SubmitText(Player player, string exhibitId, string? text)
    {
        text = Tidy(text ?? "");
        if (text.Length is 0 or > MaxLetters)
        {
            return text.Length == 0 ? "Write something first." : "That's a bit long.";
        }
        var answer = new Answer { Text = text };
        return State.Phase == MuseumPhase.Describe ? SubmitPiece(player, exhibitId, answer) : Submit(player, exhibitId, false, answer);
    }

    public string? SubmitDrawing(Player player, string exhibitId, List<List<int>> strokes) =>
        !Challenges.IsValidDrawing(strokes) ? "That drawing is too complicated. Try something simpler."
        : State.Phase == MuseumPhase.Sketch ? SubmitPortrait(player, exhibitId, strokes)
        : State.Phase is MuseumPhase.Paint or MuseumPhase.Repaint ? SubmitPiece(player, exhibitId, new Answer { Strokes = strokes })
        : Submit(player, exhibitId, true, new Answer { Strokes = strokes });

    private string? SubmitPortrait(Player player, string exhibitId, List<List<int>> strokes)
    {
        if (Current!.Id != exhibitId)
        {
            return "Too late, that one has gone.";
        }
        State.Names[player.Id] = player.Name;
        Current.Drafts[player.Id] = new Answer { Id = GameState.NewId(), IsTrue = player.Id == Current.PlayerId, AuthorIds = [player.Id], Strokes = strokes };
        return null;
    }

    private string? Submit(Player player, string exhibitId, bool isDrawing, Answer answer)
    {
        var exhibit = TasksFor(player.Id).FirstOrDefault(e => e.Id == exhibitId);
        if (State.Phase != MuseumPhase.Writing || exhibit == null || exhibit.IsDrawing != isDrawing)
        {
            return "Too late, the museum has opened.";
        }
        answer.Id = GameState.NewId();
        answer.IsTrue = exhibit.PlayerId == player.Id;
        answer.AuthorIds = [player.Id];
        exhibit.Drafts[player.Id] = answer;
        State.Names[player.Id] = player.Name;
        return null;
    }

    /// <summary>Makes everybody's typing look alike, so capitals and full stops don't give anything away.</summary>
    private static string Tidy(string text)
    {
        text = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).TrimEnd('.', ' ');
        return text.Length == 0 ? "" : char.ToUpper(text[0]) + text[1..];
    }

    /// <summary>What an answer says without its spacing and punctuation. Emoji and signs like £ count, because they can be the whole answer.</summary>
    private static string Bare(string text)
    {
        var bare = string.Concat(text.Where(c => !char.IsWhiteSpace(c) && !".,!?;:'\"()-\u2013\u2014\u2018\u2019\u201C\u201D\u2026".Contains(c))).ToLowerInvariant();
        return bare.Length == 0 ? text : bare;
    }

    public bool HasFinishedWriting(string playerId) => TasksFor(playerId).All(e => e.Drafts.ContainsKey(playerId));

    /// <summary>Takes down anything that goes too far. During writing they get another go. After that, the museum fills the gap.</summary>
    public string? Remove(string answerId)
    {
        if (State.Restorations.Any(r => r.Pieces.Any(p => p.Id == answerId)))
        {
            return RemovePiece(answerId);
        }
        var exhibit = State.Exhibits.FirstOrDefault(e => e.Drafts.Values.Any(a => a.Id == answerId));
        if (exhibit == null || exhibit.IsFinished || State.Phase == MuseumPhase.Reveal && exhibit == Current)
        {
            return "That one is already on show.";
        }
        var (author, answer) = exhibit.Drafts.First(d => d.Value.Id == answerId);
        exhibit.Drafts.Remove(author);
        if (State.Phase == MuseumPhase.Writing || State.Phase == MuseumPhase.Sketch && exhibit == Current)
        {
            return null;
        }
        if (answer.IsTrue || exhibit == Current)
        {
            exhibit.IsSkipped = true;
            if (exhibit == Current)
            {
                ShowNextExhibit();
            }
        }
        return null;
    }

    // ---------- Exhibits ----------

    private string? OpenExhibits()
    {
        if (State.Exhibits.All(e => e.Half != State.Half || e.IsSpecial || !CanShow(e)))
        {
            return "Nobody has written enough yet.";
        }
        ShowNextExhibit();
        return null;
    }

    private bool CanShow(Exhibit exhibit) => !exhibit.IsSkipped && !exhibit.IsFinished && IsHere(exhibit.PlayerId)
        && (exhibit.IsForgery || exhibit.IsValuation ? Players.Count >= MinPlayers : exhibit.PartnerId is { } partner ? IsHere(partner) && Players.Count >= MinPlayersForDoubleAct : HasEnough(exhibit));

    private bool HasEnough(Exhibit exhibit) =>
        exhibit.Drafts.Values.Any(a => a.IsTrue) && (exhibit.IsMystery ? Players.Count >= MinPlayersForMystery : exhibit.Stock.Count > 0 || exhibit.Drafts.Count > 1);

    private void ShowNextExhibit()
    {
        var next = State.Exhibits.FirstOrDefault(e => e.Half == State.Half && CanShow(e));
        State.Shown = 0;
        if (next == null)
        {
            State.CurrentId = null;
            if (State.Half == 1 && !State.IsPractice)
            {
                Enter(MuseumPhase.Scores, null);
            }
            else if (!State.IsPractice || !BeginRestoration())
            {
                Enter(MuseumPhase.Heist, HeistSeconds);
            }
            return;
        }
        State.CurrentId = next.Id;
        if (next.IsSpecial)
        {
            var (phase, seconds) = next.IsForgery ? (MuseumPhase.Sketch, SketchSeconds) : next.IsValuation ? (MuseumPhase.Value, ValueSeconds) : (MuseumPhase.Duel, DuelSeconds);
            Enter(phase, seconds);
            return;
        }
        Hang(next);
        if (next.IsMystery)
        {
            Enter(MuseumPhase.Guess, MysterySeconds);
        }
        else
        {
            Enter(MuseumPhase.Perform, null);
        }
    }

    /// <summary>The real answer, the fakes, and enough of the museum's own to make at least four.</summary>
    private void Hang(Exhibit exhibit)
    {
        if (exhibit.IsMystery)
        {
            exhibit.Answers = Players.Select(p => new Answer { Id = GameState.NewId(), IsTrue = p.Id == exhibit.PlayerId, SuspectId = p.Id, Text = p.Name }).ToList();
            return;
        }
        var truth = exhibit.Drafts.Values.First(a => a.IsTrue);
        List<Answer> answers = [truth];
        foreach (var fake in exhibit.Drafts.Values.Where(a => !a.IsTrue))
        {
            var twin = fake.Text == null ? null : answers.FirstOrDefault(a => Bare(a.Text!) == Bare(fake.Text));
            if (twin == null)
            {
                answers.Add(fake);
            }
            else
            {
                (twin.IsTrue ? twin.MatchedByIds : twin.AuthorIds).AddRange(fake.AuthorIds);
            }
        }
        foreach (var stock in exhibit.Stock)
        {
            if (answers.Count < FakesEach + 2 && answers.All(a => Bare(a.Text!) != Bare(stock)))
            {
                answers.Add(new Answer { Id = GameState.NewId(), Text = stock });
            }
        }
        var shuffled = answers.ToArray();
        random.Shuffle(shuffled);
        exhibit.Answers = [.. shuffled];
    }

    // ---------- The forgery ----------

    private string? HangPortraits()
    {
        var exhibit = Current!;
        if (!exhibit.Drafts.Values.Any(a => a.IsTrue))
        {
            return $"{exhibit.Name} hasn't sent a self-portrait yet. Wait for them, or skip this exhibit.";
        }
        if (exhibit.Drafts.Count < 3)
        {
            return "There aren't enough portraits yet. Wait for some more, or skip this exhibit.";
        }
        var portraits = exhibit.Drafts.Values.ToArray();
        random.Shuffle(portraits);
        exhibit.Answers = [.. portraits];
        Enter(MuseumPhase.Guess, ForgerySeconds);
        return null;
    }

    // ---------- The double act ----------

    public static bool IsInPair(Exhibit exhibit, string playerId) => exhibit.PartnerId != null && (exhibit.PlayerId == playerId || exhibit.PartnerId == playerId);

    public static bool DoTheyMatch(Exhibit exhibit) => exhibit.Choices.GetValueOrDefault(exhibit.PlayerId) == exhibit.Choices.GetValueOrDefault(exhibit.PartnerId!);

    /// <summary>The pair each choose one of themselves. Everybody else says whether they'll match.</summary>
    public string? Choose(Player player, string choice)
    {
        if (State.Phase != MuseumPhase.Duel || !IsHere(player.Id))
        {
            return "Too late, the bets are closed.";
        }
        var isAllowed = IsInPair(Current!, player.Id) ? IsInPair(Current!, choice) : choice is Match or Clash;
        if (!isAllowed)
        {
            return "You can't pick that.";
        }
        Current!.Choices[player.Id] = choice;
        return null;
    }

    private string? BeginDuelReveal()
    {
        var exhibit = Current!;
        string?[] missing = [exhibit.Choices.ContainsKey(exhibit.PlayerId) ? null : exhibit.Name, exhibit.Choices.ContainsKey(exhibit.PartnerId!) ? null : exhibit.PartnerName];
        if (missing.Any(m => m != null))
        {
            return $"Still waiting for {string.Join(" and ", missing.OfType<string>())}. Wait for them, or skip this exhibit.";
        }
        exhibit.RevealOrder = [exhibit.PlayerId, exhibit.PartnerId!];
        State.Shown = 0;
        Enter(MuseumPhase.Reveal, 2.5);
        return null;
    }

    // ---------- The valuation ----------

    /// <summary>The star says what the number really is, and everybody else guesses.</summary>
    public string? Appraise(Player player, int amount)
    {
        if (State.Phase != MuseumPhase.Value || !IsHere(player.Id))
        {
            return "Too late, the valuation has closed.";
        }
        if (amount is < 0 or > MaxAmount)
        {
            return "Pick a number between 0 and 999,999.";
        }
        Current!.Amounts[player.Id] = amount;
        State.Names[player.Id] = player.Name;
        return null;
    }

    private static int HowFarOut(Exhibit exhibit, string playerId) => Math.Abs(exhibit.Amounts[playerId] - exhibit.Amounts[exhibit.PlayerId]);

    private static IEnumerable<string> Appraisers(Exhibit exhibit) => exhibit.Amounts.Keys.Where(id => id != exhibit.PlayerId);

    /// <summary>Everybody whose guess was nearest. Only means something once the star has given the real number.</summary>
    public static List<string> Nearest(Exhibit exhibit) => Appraisers(exhibit).Where(id => HowFarOut(exhibit, id) == Appraisers(exhibit).Min(other => HowFarOut(exhibit, other))).ToList();

    private string? BeginValuationReveal()
    {
        var exhibit = Current!;
        if (!exhibit.Amounts.ContainsKey(exhibit.PlayerId))
        {
            return $"{exhibit.Name} hasn't sent the real number yet. Wait for them, or skip this exhibit.";
        }
        if (!Appraisers(exhibit).Any())
        {
            return "Nobody has guessed yet. Wait for them, or skip this exhibit.";
        }
        exhibit.RevealOrder = [.. Appraisers(exhibit).Except(Nearest(exhibit)).OrderByDescending(id => HowFarOut(exhibit, id)), TheRealNumber];
        State.Shown = 0;
        Enter(MuseumPhase.Reveal, exhibit.RevealOrder.Count == 1 ? 5 : 4);
        return null;
    }

    // ---------- The heist ----------

    public string? Rob(Player player, string targetId)
    {
        if (State.Phase != MuseumPhase.Heist || !IsHere(player.Id))
        {
            return "Too late, the lights are back on.";
        }
        if (targetId == player.Id || !IsHere(targetId))
        {
            return "You can't rob that person.";
        }
        State.Targets[player.Id] = targetId;
        return null;
    }

    public bool IsHeistOver => State.Phase == MuseumPhase.HeistReveal && State.Shown >= State.Robberies.Count;

    private void BeginHeistReveal()
    {
        var scores = Standings().ToDictionary(s => s.Player.Id, s => s.Score);
        // The person with the most to lose goes last.
        State.Robberies = State.Targets.Where(t => IsHere(t.Key) && IsHere(t.Value)).GroupBy(t => t.Value, t => t.Key)
            .OrderBy(g => scores[g.Key]).ThenBy(_ => random.Next())
            .Select(g => new Robbery(g.Key, [.. g], g.Count() == 1 ? Math.Min(Loot, scores[g.Key]) : 0)).ToList();
        if (State.Robberies.Count == 0)
        {
            FinishHeist();
            return;
        }
        ShowRobbery(0);
    }

    private void FinishHeist()
    {
        if (State.IsPractice)
        {
            Enter(MuseumPhase.PracticeOver, null);
        }
        else
        {
            BeginStatues();
        }
    }

    private void ShowRobbery(int shown)
    {
        State.Shown = shown;
        Enter(MuseumPhase.HeistReveal, IsRobberyLeft(shown) ? RobberySeconds : null);
    }

    private bool IsRobberyLeft(int shown) => shown < State.Robberies.Count;

    /// <summary>In a mystery the star guesses too, because sitting it out would give them away.</summary>
    public bool CanGuess(string playerId) => Current is { } exhibit && (exhibit.IsMystery || exhibit.PlayerId != playerId) && IsHere(playerId);

    public string? Guess(Player player, string answerId)
    {
        if (State.Phase == MuseumPhase.WorstVote)
        {
            return VoteForWorst(player, answerId);
        }
        if (State.Phase != MuseumPhase.Guess || !CanGuess(player.Id))
        {
            return "The guessing has finished.";
        }
        var answer = Current!.Answers.FirstOrDefault(a => a.Id == answerId);
        if (answer == null || answer.SuspectId == player.Id || !answer.IsTrue && answer.AuthorIds.Contains(player.Id))
        {
            return "You can't pick your own.";
        }
        Current.Guesses[player.Id] = answerId;
        return null;
    }

    public string? Skip()
    {
        if (State.Phase == MuseumPhase.Heist)
        {
            State.Targets.Clear();
            FinishHeist();
            return null;
        }
        if (IsRestoring && State.Phase != MuseumPhase.Worst)
        {
            State.WorstVotes.Clear();
            FinishRestoration();
            return null;
        }
        if (State.Phase is not (MuseumPhase.Perform or MuseumPhase.Sketch or MuseumPhase.Duel or MuseumPhase.Guess or MuseumPhase.Value))
        {
            return "There's nothing to skip.";
        }
        Current!.IsSkipped = true;
        ShowNextExhibit();
        return null;
    }

    // ---------- The reveal ----------

    public bool IsRevealed => State.Phase == MuseumPhase.Reveal && State.Shown >= Current!.RevealOrder.Count;

    public static List<string> Believers(Exhibit exhibit, string answerId) => exhibit.Guesses.Where(g => g.Value == answerId).Select(g => g.Key).ToList();

    private void BeginReveal()
    {
        // The least believed go first, so the best fake is still standing next to the truth at the end.
        Current!.RevealOrder = Current.Answers.OrderBy(a => a.IsTrue).ThenBy(a => Believers(Current, a.Id).Count).ThenBy(_ => random.Next()).Select(a => a.Id).ToList();
        State.Shown = 0;
        Enter(MuseumPhase.Reveal, 2.5);
    }

    private void RevealOne()
    {
        State.Shown++;
        if (IsRevealed)
        {
            FinishReveal();
            return;
        }
        if (Current!.PartnerId != null)
        {
            Enter(MuseumPhase.Reveal, 4.5);
            return;
        }
        if (Current.IsValuation)
        {
            Enter(MuseumPhase.Reveal, State.Shown == Current.RevealOrder.Count - 1 ? 4.5 : 1.3);
            return;
        }
        var hadBelievers = Believers(Current, Current.RevealOrder[State.Shown - 1]).Count > 0;
        var isTruthNext = State.Shown == Current.RevealOrder.Count - 1;
        Enter(MuseumPhase.Reveal, isTruthNext ? 5.5 : Current.IsMystery || Current.IsForgery ? hadBelievers ? 2.5 : 0.9 : hadBelievers ? 4.5 : 3);
    }

    private void FinishReveal()
    {
        State.Shown = Current!.RevealOrder.Count;
        Current.IsFinished = true;
        Enter(MuseumPhase.Reveal, null);
    }

    // ---------- Points ----------

    /// <summary>100 for spotting the truth, 50 for each person your fake fools, and 50 to the star for each person who's right, unless they all are.</summary>
    public static Dictionary<string, int> Points(Exhibit exhibit)
    {
        var points = new Dictionary<string, int>();
        void Give(string playerId, int amount) => points[playerId] = points.GetValueOrDefault(playerId) + amount * exhibit.Half;
        if (exhibit.PartnerId != null)
        {
            // The pair want to match, and everyone else wants to be right about them.
            var isMatch = DoTheyMatch(exhibit);
            foreach (var (chooser, choice) in exhibit.Choices)
            {
                if (IsInPair(exhibit, chooser) ? isMatch : choice == (isMatch ? Match : Clash))
                {
                    Give(chooser, 100);
                }
            }
            return points;
        }
        if (exhibit.IsValuation)
        {
            // Spot on is worth double, and the star gets something for being hard to pin down.
            var isExact = Nearest(exhibit).Any(id => HowFarOut(exhibit, id) == 0);
            Nearest(exhibit).ForEach(id => Give(id, isExact ? 200 : 100));
            if (!isExact)
            {
                Give(exhibit.PlayerId, 50);
            }
            return points;
        }
        var truth = exhibit.Answers.First(a => a.IsTrue);
        foreach (var (guesser, answerId) in exhibit.Guesses)
        {
            var answer = exhibit.Answers.First(a => a.Id == answerId);
            if (answer.IsTrue)
            {
                Give(guesser, 100);
            }
            foreach (var author in answer.IsTrue ? [] : answer.AuthorIds)
            {
                Give(author, 50);
            }
        }
        var right = Believers(exhibit, truth.Id).Count;
        if (right > 0 && right < RealGuesses(exhibit))
        {
            Give(exhibit.PlayerId, 50 * right);
        }
        return points;
    }

    /// <summary>The star of a mystery only pretends to guess.</summary>
    private static int RealGuesses(Exhibit exhibit) => exhibit.Guesses.Keys.Count(id => id != exhibit.PlayerId);

    /// <summary>Everybody who's still here, best first. A tie goes to whoever spotted the truth most often.</summary>
    public List<(Player Player, int Score)> Standings()
    {
        var totals = State.Exhibits.Where(e => e.IsFinished).SelectMany(Points).Concat(RestorationPoints()).GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.Sum(p => p.Value));
        foreach (var robbery in State.Robberies.Where(r => r.Amount > 0))
        {
            totals[robbery.TargetId] = totals.GetValueOrDefault(robbery.TargetId) - robbery.Amount;
            totals[robbery.ThiefIds[0]] = totals.GetValueOrDefault(robbery.ThiefIds[0]) + robbery.Amount;
        }
        return Players.Select(p => (p, totals.GetValueOrDefault(p.Id))).OrderByDescending(x => x.Item2)
            .ThenByDescending(x => State.Exhibits.Count(e => e.IsFinished && e.Guesses.TryGetValue(x.p.Id, out var guess) && e.Answers.Any(a => a.Id == guess && a.IsTrue))).ToList();
    }

    // ---------- The end ----------

    /// <summary>500 years on, the museum has everybody down as whatever the most people believed.</summary>
    private void BeginStatues()
    {
        var notes = Questions.Notes.ToArray();
        random.Shuffle(notes);
        // Counting up to the winner.
        State.Statues = Standings().AsEnumerable().Reverse().Select((s, i) => new Statue(s.Player.Id, s.Player.Name, notes[i % notes.Length],
            State.Exhibits.Where(e => e.PlayerId == s.Player.Id && e.IsFinished && !e.IsMystery).Select(WronglyRemembered).OfType<Fact>().ToList())).ToList();
        // Anybody who was on show less often has their ruined painting hung up instead.
        foreach (var statue in State.Statues.Where(s => s.Facts.Count < 2))
        {
            statue.Facts.AddRange(State.Restorations.Where(r => r.PlayerId == statue.PlayerId && r.Repainted != null).Select(r => new Fact(r.Text, null, r.Repainted!.Strokes)));
        }
        Enter(MuseumPhase.Statues, StatueSeconds);
        ShowStatue(1);
    }

    private Fact? WronglyRemembered(Exhibit exhibit) => exhibit.Answers.Where(a => !a.IsTrue)
        .OrderByDescending(a => Believers(exhibit, a.Id).Count).ThenByDescending(a => a.AuthorIds.Count).ThenBy(_ => random.Next())
        .Select(a => new Fact(exhibit.Text, a.Text, a.Strokes)).FirstOrDefault();

    private void ShowStatue(int number)
    {
        State.Shown = number;
        Enter(MuseumPhase.Statues, StatueSeconds);
    }

    private void Finish()
    {
        State.Prizes = GivePrizes();
        Enter(MuseumPhase.Finish, null);
    }

    private List<Prize> GivePrizes()
    {
        var finished = State.Exhibits.Where(e => e.IsFinished && e.HasAnswers).ToList();
        int Stolen(string id) => State.Robberies.Where(r => r.ThiefIds.Contains(id)).Sum(r => r.Amount);
        int Ruined(string id) => RestorationPoints().GetValueOrDefault(id) / 50;
        int Fooled(string id) => finished.Sum(e => e.Answers.Where(a => !a.IsTrue && a.AuthorIds.Contains(id)).Sum(a => Believers(e, a.Id).Count));
        int Right(string id) => finished.Count(e => e.Guesses.TryGetValue(id, out var g) && e.Answers.Any(a => a.Id == g && a.IsTrue));
        int Wrong(string id) => finished.Count(e => e.PlayerId != id && e.Guesses.ContainsKey(id)) - Right(id);
        int KnownBy(string id) => finished.Where(e => e.PlayerId == id).Sum(e => Believers(e, e.Answers.First(a => a.IsTrue).Id).Count);
        int MissedBy(string id) => finished.Where(e => e.PlayerId == id).Sum(RealGuesses) - KnownBy(id);
        List<(Func<string, int> Score, string Title, Func<int, string> Why)> prizes =
        [
            (Fooled, "Best Forger", n => $"fooled people {Times(n)}"),
            (Right, "Head of Research", n => $"spotted the truth {Times(n)}"),
            (Ruined, "Head of Repairs", n => $"got {n} {(n == 1 ? "vote" : "votes")} for ruining a painting"),
            (Stolen, "Cat Burglar", n => $"made off with {n} points"),
            (Wrong, "Will Believe Anything", n => $"fell for a fake {Times(n)}"),
            (MissedBy, "Total Mystery", n => $"baffled people {Times(n)}"),
            (KnownBy, "Open Book", n => $"was guessed right {Times(n)}")
        ];
        var given = new List<Prize>();
        foreach (var (score, title, why) in prizes)
        {
            var best = Players.Where(p => given.All(g => g.PlayerId != p.Id)).OrderByDescending(p => score(p.Id)).ThenBy(_ => random.Next()).FirstOrDefault();
            if (best != null && given.Count < 4 && score(best.Id) > 0)
            {
                given.Add(new Prize(best.Id, title, why(score(best.Id))));
            }
        }
        return given;
    }

    private static string Times(int n) => n switch { 1 => "once", 2 => "twice", _ => $"{n} times" };
}
