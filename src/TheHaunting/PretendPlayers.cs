using TheHaunting.Game;
using TheHaunting.Museum;
using TheHaunting.Party;
using TheHaunting.Quiz;

namespace TheHaunting;

/// <summary>Made-up players who fill the empty seats in a practice, so the host can show how a game works with nobody else there. They never play for real.</summary>
public class PretendPlayers(Random random)
{
    /// <summary>Enough for every step of a practice to look right.</summary>
    public const int Seats = 5;
    /// <summary>How likely each one is to do something every half second, so they don't all answer at once.</summary>
    private const double Eagerness = 0.2;

    private static readonly string[] Names = ["Pam", "Ken", "Sue", "Bob", "Val"];

    /// <summary>Simple faces and houses, for anything that needs drawing.</summary>
    private static readonly List<List<int>>[] Doodles =
    [
        [Circle(500, 500, 320), Circle(390, 420, 35), Circle(610, 420, 35), [370, 620, 430, 680, 500, 700, 570, 680, 630, 620]],
        [[250, 850, 250, 450, 500, 200, 750, 450, 750, 850, 250, 850], [430, 850, 430, 620, 570, 620, 570, 850], [200, 480, 500, 180, 800, 480]],
        [Circle(500, 300, 130), [500, 430, 500, 700], [500, 700, 380, 880], [500, 700, 620, 880], [330, 460, 500, 540, 670, 400]]
    ];

    private static List<int> Circle(int x, int y, int radius) => Enumerable.Range(0, 25)
        .SelectMany(i => new[] { x + (int)(radius * Math.Cos(i * Math.Tau / 24)), y + (int)(radius * Math.Sin(i * Math.Tau / 24)) }).ToList();

    public static void FillSeats(GameState state, int needed, int seats = Seats)
    {
        if (state.Players.Count >= needed)
        {
            return;
        }
        var spare = Names.Except(state.Players.Select(p => p.Name), StringComparer.OrdinalIgnoreCase).Take(seats - state.Players.Count);
        state.Players.AddRange(spare.Select(name => new Player { Name = name, IsPretend = true }));
    }

    public static void Leave(GameState state) => state.Players.RemoveAll(p => p.IsPretend);

    /// <summary>Returns true if any of them did something.</summary>
    public bool Act(GameEngine engine, MuseumEngine? museum, QuizEngine? quiz, IPartyGame? party = null)
    {
        var acted = false;
        foreach (var player in engine.State.Players.Where(p => p.IsPretend).ToList())
        {
            if (random.NextDouble() < Eagerness)
            {
                acted |= party != null ? party.PlayFor(player) : quiz != null ? Compete(quiz, player) : museum != null ? Visit(museum, player) : Play(engine, player);
            }
        }
        return acted;
    }

    /// <summary>Long enough for the room to read the question first.</summary>
    private const double ThinkingSeconds = 7;

    private bool Compete(QuizEngine quiz, Player player)
    {
        if (quiz.IsPaused)
        {
            return false;
        }
        if (quiz.State.Phase == QuizPhase.Dash)
        {
            return quiz.DashOf(player.Id) is { } dash && quiz.RunnerOf(dash) == player.Id && quiz.CurrentStatement(dash) is { } statement
                && quiz.AnswerDash(player, dash.Position, IsClever() == statement.IsTrue) == null;
        }
        if (quiz.State.Phase == QuizPhase.Describe)
        {
            return quiz.DescriberId == player.Id && quiz.Elapsed > ThinkingSeconds * (quiz.State.Cards.Count - 0.5)
                && quiz.FinishCard(player, quiz.State.Cards.Count, IsClever()) == null;
        }
        var team = quiz.TeamOf(player.Id);
        // They leave shared decisions to a real partner.
        var hasRealPartner = team != null && quiz.Members(team).Any(p => !p.IsPretend);
        if (quiz.Elapsed < ThinkingSeconds || !quiz.IsWaitingFor(player.Id) || hasRealPartner && quiz.Round is not (QuizRound.Snap or QuizRound.NearestWins))
        {
            return false;
        }
        var turn = quiz.TurnOf(player.Id)!;
        return quiz.State.Phase switch
        {
            QuizPhase.Stake => quiz.Bet(player, Pick(QuizEngine.Stakes)) == null,
            QuizPhase.Pick => quiz.ChooseTopic(player, Pick(quiz.VictimOf(player.Id)!.Topics)) == null,
            QuizPhase.Question when turn.NumberQuestion is { } number => quiz.Guess(player, (long)(number.Answer * (number.IsYear ? 0.99 + random.NextDouble() * 0.02 : 0.5 + random.NextDouble()))) == null,
            QuizPhase.Question => quiz.LockIn(player, IsClever() ? turn.Question!.Correct : random.Next(turn.Question!.Options.Count)) == null,
            _ => false
        };
    }

    private bool IsClever() => random.NextDouble() < 0.6;

    private bool Visit(MuseumEngine museum, Player player)
    {
        if (museum.State.Phase == MuseumPhase.Writing && museum.TasksFor(player.Id).FirstOrDefault(e => !e.Drafts.ContainsKey(player.Id)) is { } task)
        {
            // The museum's own fakes suit the question, so they do for the truth as well.
            var line = task.Stock.FirstOrDefault(s => task.Drafts.Values.All(d => d.Text != s)) ?? Pick(task.Stock);
            return museum.SubmitText(player, task.Id, line) == null;
        }
        var restoration = museum.RestorationFor(player.Id);
        if (restoration != null && museum.PieceNow(restoration) == null)
        {
            return (museum.State.Phase == MuseumPhase.Describe ? museum.SubmitText(player, restoration.Id, Pick(Questions.Guesswork)) : museum.SubmitDrawing(player, restoration.Id, Pick(Doodles))) == null;
        }
        var exhibit = museum.Current;
        switch (museum.State.Phase)
        {
            case MuseumPhase.Sketch when !exhibit!.Drafts.ContainsKey(player.Id):
                return museum.SubmitDrawing(player, exhibit.Id, Pick(Doodles)) == null;
            case MuseumPhase.Duel when !exhibit!.Choices.ContainsKey(player.Id):
                return museum.Choose(player, Pick<string>(MuseumEngine.IsInPair(exhibit, player.Id) ? [exhibit.PlayerId, exhibit.PartnerId!] : [MuseumEngine.Match, MuseumEngine.Clash])) == null;
            case MuseumPhase.Value when !exhibit!.Amounts.ContainsKey(player.Id):
                return museum.Appraise(player, random.Next(2, 40)) == null;
            case MuseumPhase.WorstVote when museum.CanJudge(player.Id) && !museum.State.WorstVotes.ContainsKey(player.Id):
                return museum.Guess(player, Pick(museum.State.Restorations.Where(r => !MuseumEngine.HadAHandIn(r, player.Id)).ToList()).Id) == null;
            case MuseumPhase.Heist when !museum.State.Targets.ContainsKey(player.Id):
                return museum.Rob(player, Pick(museum.Players.Where(p => p != player).ToList()).Id) == null;
        }
        return museum.State.Phase == MuseumPhase.Guess && museum.CanGuess(player.Id) && !museum.Current!.Guesses.ContainsKey(player.Id)
            && museum.Guess(player, Pick(museum.Current.Answers).Id) == null;
    }

    private bool Play(GameEngine engine, Player player)
    {
        switch (engine.State.Phase)
        {
            case Phase.Roles when !player.Ready:
                player.Ready = true;
                return true;
            case Phase.Challenge when player.Alive && !Challenges.HasAnswered(engine.State.Challenge!, player):
                return engine.SubmitAnswers(player, engine.State.Challenge!.Questions.Select(_ => SomeoneElse(engine, player)).ToList()) == null;
            case Phase.Debate when engine.State.Call is { Answered: false } call && call.PlayerId == player.Id:
                return engine.AnswerCall(player) == null;
            case Phase.Vote when player.Alive && player.VoteId == null:
                return engine.SubmitVote(player, SomeoneElse(engine, player)) == null;
            case Phase.Night when player.Alive && player.Night == null:
                return engine.SubmitNight(player, new NightChoice(SomeoneElse(engine, player))) == null;
            case Phase.Ghosts when player.Alive && player.LastWords == null:
                return engine.SubmitLastWords(player, Pick(Doodles)) == null;
            case Phase.Ghosts when !player.Alive && player.Message == null:
                return engine.SubmitMessage(player, new GhostMessage(SomeoneElse(engine, player), random.Next(2) == 0)) == null;
            default:
                return false;
        }
    }

    private string SomeoneElse(GameEngine engine, Player player) => Pick(engine.Living.Where(p => p != player).ToList()).Id;

    private T Pick<T>(IReadOnlyList<T> items) => items[random.Next(items.Count)];
}
