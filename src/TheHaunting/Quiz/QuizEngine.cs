using TheHaunting.Game;

namespace TheHaunting.Quiz;

/// <param name="Questions">How many each team plays. A describing turn or the final counts as one.</param>
public record RoundInfo(string Title, string Rule, int Questions);

/// <summary>The rules of Two Heads, a quiz for teams of two where each partner only ever has half of what they need. It knows nothing about the web, and players are borrowed from the lobby.</summary>
public class QuizEngine(QuizState state, Func<IReadOnlyList<Player>> roster, GameHistory history, Random random, Func<DateTime>? clock = null)
{
    public const int MinPlayers = 4;
    public const int RightPoints = 100;
    public const int FastestBonus = 50;
    public const int SnapPoints = 200;
    public const int NearestPoints = 300;
    public const int SecondNearestPoints = 150;
    public const int SurvivedPoints = 200;
    public const int SabotagePoints = 100;
    public const int DashPoints = 50;
    /// <summary>In the final, this many right in a row passes the phone over, so one of them can't do it all.</summary>
    public const int LongestStreak = 3;
    public static readonly int[] Stakes = [100, 200, 300];

    private const int Colours = 5;
    private const int TopicsOffered = 4;
    private const int CardsInHand = 30;
    private const int StatementsEach = 60;
    private const double RevealSeconds = 4;

    public static readonly IReadOnlyDictionary<QuizRound, RoundInfo> Rounds = new Dictionary<QuizRound, RoundInfo>
    {
        [QuizRound.SplitScreen] = new("Split Brain", "One of you has the question. The other has the answers. Start talking.", 4),
        [QuizRound.NearestWins] = new("Average Intelligence", "You each guess the number. Your team's answer is the average.", 3),
        [QuizRound.DontSayIt] = new("Tongue-Tied", "Describe the word to your partner without using the banned ones.", 1),
        [QuizRound.BackYourPartner] = new("Trust Your Other Half", "One of you sees the topic and bets. The other has to answer.", 2),
        [QuizRound.Snap] = new("Great Minds", "Answer in secret. You only score if you're both right.", 3),
        [QuizRound.Sabotage] = new("Crossed Wires", "Choose the topic another team has to face.", 1),
        [QuizRound.Final] = new("It's Alive!", "True or false, as fast as you can. Get one wrong and your partner takes over.", 1)
    };

    private readonly Func<DateTime> now = clock ?? (() => DateTime.UtcNow);

    public QuizState State { get; set; } = state;
    public IReadOnlyList<Player> Players => roster();
    public QuizRound Round => (QuizRound)State.RoundIndex;
    public int QuestionsInRound => State.IsPractice ? 1 : Rounds[Round].Questions;
    /// <summary>Teams with somebody still in them.</summary>
    public List<Team> Teams => State.Teams.Where(t => Members(t).Count > 0).ToList();
    public Card? CurrentCard => State.Phase == QuizPhase.Describe ? State.Cards.FirstOrDefault(c => c.Result == CardResult.Waiting) : null;
    public string Step => $"{State.Phase}:{State.RoundIndex}:{State.Number}:{State.IsShown}";

    public List<Player> Members(Team team) => team.MemberIds.Select(id => Players.FirstOrDefault(p => p.Id == id)).OfType<Player>().ToList();

    public Team? TeamOf(string playerId) => State.Teams.FirstOrDefault(t => t.MemberIds.Contains(playerId));

    public Turn? TurnOf(string playerId) => TeamOf(playerId) is { } team ? State.Turns.FirstOrDefault(t => t.TeamId == team.Id) : null;

    /// <summary>If it's a draw, whoever made fewer mistakes in the final is ahead.</summary>
    public List<Team> Standings() => Teams.OrderByDescending(t => t.Score).ThenBy(t => State.Dashes.FirstOrDefault(d => d.TeamId == t.Id)?.Wrong).ToList();

    public static QuizEngine Start(Func<IReadOnlyList<Player>> roster, GameHistory history, Random random, Func<DateTime>? clock = null, bool isPractice = false)
    {
        var engine = new QuizEngine(new QuizState { IsPractice = isPractice }, roster, history, random, clock);
        engine.DrawTeams();
        engine.Enter(QuizPhase.Teams, null);
        return engine;
    }

    // ---------- Teams ----------

    private void DrawTeams()
    {
        var people = Players.ToArray();
        random.Shuffle(people);
        // In a practice, real people are paired with each other before anybody made up.
        people = [.. people.OrderBy(p => p.IsPretend)];
        State.Teams = people.Chunk(2).Where(pair => pair.Length == 2).Select((pair, i) => NewTeam(i, pair.Select(p => p.Id))).ToList();
        if (people.Length % 2 == 1 && State.Teams.Count > 0)
        {
            State.Teams[^1].MemberIds.Add(people[^1].Id);
        }
    }

    private static Team NewTeam(int colour, IEnumerable<string> memberIds) => new() { Id = GameState.NewId(), Colour = colour, MemberIds = memberIds.ToList() };

    public string? Shuffle()
    {
        if (State.Phase != QuizPhase.Teams)
        {
            return "The teams are fixed once the quiz starts.";
        }
        DrawTeams();
        return null;
    }

    public string? Swap(string oneId, string otherId)
    {
        if (State.Phase != QuizPhase.Teams)
        {
            return "The teams are fixed once the quiz starts.";
        }
        if (TeamOf(oneId) is not { } one || TeamOf(otherId) is not { } other || one == other)
        {
            return "Pick two people from different teams.";
        }
        one.MemberIds[one.MemberIds.IndexOf(oneId)] = otherId;
        other.MemberIds[other.MemberIds.IndexOf(otherId)] = oneId;
        return null;
    }

    /// <summary>Finds a team for anyone who joined late. Returns true if somebody was waiting for one.</summary>
    private bool SeatNewcomers()
    {
        var newcomers = Players.Where(p => TeamOf(p.Id) == null).ToList();
        foreach (var newcomer in newcomers)
        {
            var alone = Teams.FirstOrDefault(t => Members(t).Count == 1);
            var crowded = Teams.FirstOrDefault(t => Members(t).Count > 2);
            if (alone == null && crowded != null)
            {
                var mover = Members(crowded)[^1];
                crowded.MemberIds.Remove(mover.Id);
                var colour = Enumerable.Range(0, Colours).Except(Teams.Select(t => t.Colour)).FirstOrDefault();
                var team = NewTeam(colour, [mover.Id, newcomer.Id]);
                // Starting from nothing halfway through would be hopeless.
                team.Score = Teams.Min(t => t.Score);
                State.Teams.Add(team);
                continue;
            }
            (alone ?? Teams.MinBy(t => Members(t).Count))?.MemberIds.Add(newcomer.Id);
        }
        return newcomers.Count > 0;
    }

    // ---------- Moving on ----------

    public string? Next()
    {
        switch (State.Phase)
        {
            case QuizPhase.Teams when Teams.Count < 2: return "You need at least two teams.";
            case QuizPhase.Teams: BeginRound(0); break;
            case QuizPhase.Intro: BeginPlay(); break;
            case QuizPhase.Stake: CloseBets(); break;
            case QuizPhase.Pick: AskSabotaged(); break;
            case QuizPhase.Question: Enter(QuizPhase.Reveal, RevealSeconds); break;
            case QuizPhase.Reveal when !State.IsShown: ShowAnswer(); break;
            case QuizPhase.Reveal: AfterQuestion(); break;
            case QuizPhase.Ready: BeginDescribing(); break;
            case QuizPhase.Describe: EndTurn(); break;
            case QuizPhase.TurnOver: AfterTurn(); break;
            case QuizPhase.Dash: EndDash(); break;
            case QuizPhase.Scores: BeginRound(State.RoundIndex + 1); break;
            case QuizPhase.Winner or QuizPhase.PracticeOver:
                State = new QuizState();
                DrawTeams();
                Enter(QuizPhase.Teams, null);
                break;
        }
        return null;
    }

    /// <summary>Clocks run out, and questions close once everybody is in. Returns true if something changed.</summary>
    public bool Tick()
    {
        if (State.Phase is QuizPhase.Teams or QuizPhase.Intro or QuizPhase.Scores && SeatNewcomers())
        {
            return true;
        }
        if (IsPaused || State.Limit == null)
        {
            return false;
        }
        var isUp = Elapsed >= State.Limit;
        switch (State.Phase)
        {
            case QuizPhase.Stake or QuizPhase.Pick or QuizPhase.Question when isUp || Players.All(p => !IsWaitingFor(p.Id)):
            case QuizPhase.Reveal when isUp && !State.IsShown:
            case QuizPhase.Describe or QuizPhase.Dash when isUp:
                Next();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Drops this question or turn. Nobody scores.</summary>
    public string? Skip()
    {
        switch (State.Phase)
        {
            case QuizPhase.Stake or QuizPhase.Pick or QuizPhase.Question or QuizPhase.Reveal when !State.IsShown:
                AfterQuestion();
                return null;
            case QuizPhase.Ready or QuizPhase.Describe:
                AfterTurn();
                return null;
            default:
                return "There's nothing to skip.";
        }
    }

    /// <summary>The host's word is final.</summary>
    public string? Adjust(string teamId, int points)
    {
        if (State.Teams.FirstOrDefault(t => t.Id == teamId) is not { } team)
        {
            return "That team has gone.";
        }
        team.Score += points;
        return null;
    }

    private void Enter(QuizPhase phase, double? limit)
    {
        State.Phase = phase;
        State.Limit = limit;
        RestartClock();
    }

    private void BeginRound(int index)
    {
        SeatNewcomers();
        State.RoundIndex = index;
        State.Number = 0;
        State.Turns = [];
        State.Gains = [];
        State.IsShown = false;
        State.DescribingTeamId = null;
        Enter(QuizPhase.Intro, null);
    }

    private void BeginPlay()
    {
        switch (Round)
        {
            case QuizRound.DontSayIt: NextToDescribe(); break;
            case QuizRound.Final: BeginDash(); break;
            default: NextQuestion(); break;
        }
    }

    private void EndRound()
    {
        if (State.IsPractice)
        {
            BeginRound(State.RoundIndex + 1);
            return;
        }
        Enter(QuizPhase.Scores, null);
    }

    // ---------- The clock ----------

    public bool IsPaused => State.RunningSince == null;

    public double Elapsed => State.Elapsed + (State.RunningSince is { } since ? (now() - since).TotalSeconds : 0);

    public bool HasTimer => State.Phase is QuizPhase.Stake or QuizPhase.Pick or QuizPhase.Question or QuizPhase.Describe or QuizPhase.Dash;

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

    // ---------- Questions ----------

    private void NextQuestion()
    {
        State.Number++;
        State.IsShown = false;
        State.Gains = [];
        State.Turns = Teams.Select(team =>
        {
            var members = Members(team);
            return new Turn { TeamId = team.Id, LeadId = members[(State.Number - 1) % members.Count].Id };
        }).ToList();
        switch (Round)
        {
            case QuizRound.NearestWins:
                var number = Pick(QuizNumbers.All, q => q.Text);
                State.Turns.ForEach(t => t.NumberQuestion = number);
                Enter(QuizPhase.Question, 40);
                break;
            case QuizRound.Sabotage:
                OfferTopics();
                Enter(QuizPhase.Pick, 25);
                break;
            case QuizRound.BackYourPartner:
                AskEveryone();
                Enter(QuizPhase.Stake, 20);
                break;
            default:
                AskEveryone();
                Enter(QuizPhase.Question, Round == QuizRound.SplitScreen ? 40 : 25);
                break;
        }
    }

    private void AskEveryone()
    {
        var question = Prepare(Pick(QuizQuestions.All, q => q.Text));
        State.Turns.ForEach(t => Ask(t, question));
    }

    private void Ask(Turn turn, Question question)
    {
        var order = Enumerable.Range(0, question.Options.Count).ToArray();
        random.Shuffle(order);
        turn.Question = question;
        turn.Order = [.. order];
    }

    /// <summary>The right answer is always written first, so mix them up.</summary>
    private Question Prepare(QuizQuestion written)
    {
        string[] options = [written.Right, .. written.Wrong];
        random.Shuffle(options);
        return new Question { Topic = written.Topic, Text = written.Text, Options = [.. options], Correct = Array.IndexOf(options, written.Right) };
    }

    private T Pick<T>(IEnumerable<T> items, Func<T, string> name)
    {
        var used = new List<string>();
        var chosen = history.Pick(items, i => "quiz:" + name(i), used, random);
        history.Uses[used[0]] = history.Uses.GetValueOrDefault(used[0]) + 1;
        return chosen;
    }

    /// <summary>The one who answers for the team, when only one of them does. Alone, you do both jobs.</summary>
    public bool IsAnswerer(Turn turn, string playerId) => Round switch
    {
        QuizRound.SplitScreen or QuizRound.BackYourPartner => turn.LeadId != playerId || IsOnTheirOwn(turn, playerId),
        _ => true
    };

    public bool IsLead(Turn turn, string playerId) => turn.LeadId == playerId || IsOnTheirOwn(turn, playerId);

    /// <summary>Also true for a real person whose partner is made up, as there's nobody to talk to.</summary>
    private bool IsOnTheirOwn(Turn turn, string playerId) =>
        State.Teams.FirstOrDefault(t => t.Id == turn.TeamId) is { } team && Members(team).All(p => p.Id == playerId || p.IsPretend && !Members(team).First(m => m.Id == playerId).IsPretend);

    public bool IsWaitingFor(string playerId)
    {
        if (TurnOf(playerId) is not { } turn)
        {
            return false;
        }
        return State.Phase switch
        {
            QuizPhase.Stake => IsLead(turn, playerId) && turn.Stake == null,
            QuizPhase.Pick => State.Turns.Any(t => t.SaboteurId == turn.TeamId && t.Topic == null),
            QuizPhase.Question when Round == QuizRound.NearestWins => !turn.Guesses.ContainsKey(playerId),
            QuizPhase.Question when Round == QuizRound.Snap => !turn.Choices.ContainsKey(playerId),
            QuizPhase.Question => IsAnswerer(turn, playerId) && !turn.Choices.ContainsKey(turn.TeamId),
            _ => false
        };
    }

    private const string TooLate = "Too late, that's closed.";

    public string? LockIn(Player player, int option)
    {
        if (State.Phase != QuizPhase.Question || TurnOf(player.Id) is not { Question: { } question } turn)
        {
            return TooLate;
        }
        if (!IsAnswerer(turn, player.Id))
        {
            return "Your partner has to answer this one.";
        }
        if (option < 0 || option >= question.Options.Count)
        {
            return "Pick one of the answers.";
        }
        if (!turn.Choices.TryAdd(Round == QuizRound.Snap ? player.Id : turn.TeamId, option))
        {
            return "Your answer is already locked in.";
        }
        turn.LockedAt = Elapsed;
        return null;
    }

    public string? Guess(Player player, long number)
    {
        if (State.Phase != QuizPhase.Question || TurnOf(player.Id) is not { NumberQuestion: not null } turn)
        {
            return TooLate;
        }
        if (number is < 0 or > 1_000_000_000)
        {
            return "Try a sensible number.";
        }
        return turn.Guesses.TryAdd(player.Id, number) ? null : "Your guess is already locked in.";
    }

    public string? Bet(Player player, int stake)
    {
        if (State.Phase != QuizPhase.Stake || TurnOf(player.Id) is not { } turn)
        {
            return TooLate;
        }
        if (!IsLead(turn, player.Id) || !Stakes.Contains(stake))
        {
            return "Your partner is placing the bet.";
        }
        turn.Stake = stake;
        return null;
    }

    private void CloseBets()
    {
        State.Turns.ForEach(t => t.Stake ??= Stakes[0]);
        Enter(QuizPhase.Question, 25);
    }

    // ---------- Sabotage ----------

    /// <summary>Each team picks for the next one along, so everybody is somebody's victim.</summary>
    private void OfferTopics()
    {
        for (var i = 0; i < State.Turns.Count; i++)
        {
            var topics = QuizQuestions.Topics.ToArray();
            random.Shuffle(topics);
            State.Turns[i].SaboteurId = State.Turns[(i + 1) % State.Turns.Count].TeamId;
            State.Turns[i].Topics = topics.Take(TopicsOffered).ToList();
        }
    }

    public Turn? VictimOf(string playerId) => TeamOf(playerId) is { } team ? State.Turns.FirstOrDefault(t => t.SaboteurId == team.Id) : null;

    public string? ChooseTopic(Player player, string topic)
    {
        if (State.Phase != QuizPhase.Pick || VictimOf(player.Id) is not { } victim)
        {
            return TooLate;
        }
        if (victim.Topic != null)
        {
            return "Your team has already chosen.";
        }
        if (!victim.Topics.Contains(topic))
        {
            return "Pick one of the topics.";
        }
        victim.Topic = topic;
        return null;
    }

    private void AskSabotaged()
    {
        foreach (var turn in State.Turns)
        {
            turn.Topic ??= turn.Topics[random.Next(turn.Topics.Count)];
            Ask(turn, Prepare(Pick(QuizQuestions.All.Where(q => q.Topic == turn.Topic), q => q.Text)));
        }
        Enter(QuizPhase.Question, 30);
    }

    // ---------- Answers and points ----------

    /// <summary>Null when nobody in the team guessed.</summary>
    public static double? Average(Turn turn) => turn.Guesses.Count == 0 ? null : turn.Guesses.Values.Average();

    public bool IsRight(Turn turn)
    {
        if (turn.Question is not { } question)
        {
            return false;
        }
        if (Round != QuizRound.Snap)
        {
            return turn.Choices.GetValueOrDefault(turn.TeamId, -1) == question.Correct;
        }
        var members = State.Teams.FirstOrDefault(t => t.Id == turn.TeamId) is { } team ? Members(team) : [];
        return members.Count > 0 && members.All(p => turn.Choices.GetValueOrDefault(p.Id, -1) == question.Correct);
    }

    private void ShowAnswer()
    {
        State.IsShown = true;
        State.Gains = [];
        foreach (var turn in State.Turns)
        {
            switch (Round)
            {
                case QuizRound.SplitScreen when IsRight(turn): Award(turn.TeamId, RightPoints); break;
                case QuizRound.Snap when IsRight(turn): Award(turn.TeamId, SnapPoints); break;
                case QuizRound.BackYourPartner: Award(turn.TeamId, IsRight(turn) ? turn.Stake!.Value : -turn.Stake!.Value); break;
                case QuizRound.Sabotage when IsRight(turn): Award(turn.TeamId, SurvivedPoints); break;
                case QuizRound.Sabotage: Award(turn.SaboteurId!, SabotagePoints); break;
            }
        }
        if (Round == QuizRound.SplitScreen && State.Turns.Where(IsRight).MinBy(t => t.LockedAt) is { } fastest)
        {
            Award(fastest.TeamId, FastestBonus);
        }
        if (Round == QuizRound.NearestWins)
        {
            var places = State.Turns.Where(t => Average(t) != null).GroupBy(t => Math.Abs(Average(t)!.Value - t.NumberQuestion!.Answer)).OrderBy(g => g.Key).ToList();
            places.FirstOrDefault()?.ToList().ForEach(t => Award(t.TeamId, NearestPoints));
            if (State.Turns.Count > 2)
            {
                places.Skip(1).FirstOrDefault()?.ToList().ForEach(t => Award(t.TeamId, SecondNearestPoints));
            }
        }
    }

    private void Award(string teamId, int points)
    {
        State.Gains[teamId] = State.Gains.GetValueOrDefault(teamId) + points;
        if (State.Teams.FirstOrDefault(t => t.Id == teamId) is { } team)
        {
            team.Score += points;
        }
    }

    private void AfterQuestion()
    {
        if (State.Number < QuestionsInRound)
        {
            NextQuestion();
        }
        else
        {
            EndRound();
        }
    }

    // ---------- Don't Say It ----------

    /// <summary>Whoever is describing. It's a different one of them from last time they led.</summary>
    public string? DescriberId => State.Turns.FirstOrDefault(t => t.TeamId == State.DescribingTeamId)?.LeadId;

    private void NextToDescribe()
    {
        var done = State.Turns.Select(t => t.TeamId).ToList();
        // In the practice one team shows everybody else how it goes, and real people come first.
        var next = State.IsPractice && done.Count > 0 ? null
            : Teams.Where(t => !done.Contains(t.Id)).OrderBy(t => State.IsPractice ? Members(t).Count(p => p.IsPretend) : 0).ThenBy(t => t.Score).FirstOrDefault();
        if (next == null)
        {
            EndRound();
            return;
        }
        var members = Members(next);
        State.Number++;
        State.Gains = [];
        State.Cards = [];
        State.DescribingTeamId = next.Id;
        State.Turns.Add(new Turn { TeamId = next.Id, LeadId = (members.FirstOrDefault(p => State.IsPractice && !p.IsPretend) ?? members[random.Next(members.Count)]).Id });
        Enter(QuizPhase.Ready, null);
    }

    private void BeginDescribing()
    {
        DealCard();
        Enter(QuizPhase.Describe, State.IsPractice ? 30 : 45);
    }

    private void DealCard()
    {
        if (State.Cards.Count < CardsInHand)
        {
            var card = Pick(QuizWords.All, w => w.Word);
            State.Cards.Add(new Card { Word = card.Word, Banned = [.. card.Banned] });
        }
    }

    public string? FinishCard(Player player, int number, bool isGot)
    {
        if (State.Phase != QuizPhase.Describe || player.Id != DescriberId)
        {
            return TooLate;
        }
        // A double tap would finish the next card too.
        if (number != State.Cards.Count || CurrentCard is not { } card)
        {
            return null;
        }
        card.Result = isGot ? CardResult.Got : CardResult.Passed;
        if (isGot)
        {
            Award(State.DescribingTeamId!, RightPoints);
        }
        DealCard();
        return null;
    }

    public string? Buzz(Player player, int number)
    {
        if (State.Phase != QuizPhase.Describe || number != State.Cards.Count || CurrentCard is not { } card)
        {
            return TooLate;
        }
        if (TeamOf(player.Id)?.Id == State.DescribingTeamId)
        {
            return "You can't buzz your own team.";
        }
        card.Result = CardResult.Buzzed;
        card.BuzzedById = player.Id;
        DealCard();
        return null;
    }

    private void EndTurn() => Enter(QuizPhase.TurnOver, null);

    private void AfterTurn()
    {
        NextToDescribe();
    }

    // ---------- The final ----------

    private void BeginDash()
    {
        State.Number = 1;
        State.Gains = [];
        var count = Math.Min(StatementsEach, QuizStatements.All.Length);
        var pool = Enumerable.Range(0, count).Aggregate(new List<Statement>(), (chosen, _) =>
        {
            chosen.Add(Pick(QuizStatements.All.Except(chosen), s => s.Text));
            return chosen;
        });
        State.Dashes = Teams.Select(team =>
        {
            // Everybody gets the same ones in a different order, so it's fair but listening in is no use.
            var mine = pool.ToArray();
            random.Shuffle(mine);
            return new Dash { TeamId = team.Id, ActiveId = Members(team)[0].Id, Statements = [.. mine] };
        }).ToList();
        Enter(QuizPhase.Dash, State.IsPractice ? 30 : 75);
    }

    public Dash? DashOf(string playerId) => TeamOf(playerId) is { } team ? State.Dashes.FirstOrDefault(d => d.TeamId == team.Id) : null;

    public Statement? CurrentStatement(Dash dash) => dash.Position < dash.Statements.Count ? dash.Statements[dash.Position] : null;

    /// <summary>Whoever's turn it is, or whoever is left if they've gone.</summary>
    public string? RunnerOf(Dash dash)
    {
        var members = State.Teams.FirstOrDefault(t => t.Id == dash.TeamId) is { } team ? Members(team) : [];
        return (members.FirstOrDefault(p => p.Id == dash.ActiveId) ?? members.FirstOrDefault())?.Id;
    }

    public string? AnswerDash(Player player, int position, bool isTrue)
    {
        if (State.Phase != QuizPhase.Dash || IsPaused || DashOf(player.Id) is not { } dash)
        {
            return TooLate;
        }
        if (RunnerOf(dash) != player.Id || position != dash.Position || CurrentStatement(dash) is not { } statement)
        {
            return null;
        }
        dash.Position++;
        var isRight = statement.IsTrue == isTrue;
        if (isRight)
        {
            dash.Right++;
            dash.Streak++;
            Award(dash.TeamId, DashPoints);
        }
        else
        {
            dash.Wrong++;
        }
        if (!isRight || dash.Streak >= LongestStreak)
        {
            var members = Members(State.Teams.First(t => t.Id == dash.TeamId));
            dash.ActiveId = members[(members.IndexOf(player) + 1) % members.Count].Id;
            dash.Streak = 0;
        }
        return null;
    }

    private void EndDash() => Enter(State.IsPractice ? QuizPhase.PracticeOver : QuizPhase.Winner, null);
}
