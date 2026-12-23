using System.Text.Json;
using TheHaunting.Game;
using TheHaunting.Quiz;

namespace TheHaunting.Tests;

public class QuizTests
{
    private static readonly string[] Names = ["Dave", "Gran", "Tom", "Priya", "Lou", "Mags", "Ken", "Sue", "Bart", "Wilma"];

    private DateTime now = new(2026, 12, 25, 20, 0, 0, DateTimeKind.Utc);
    private readonly List<Player> players = [];
    private readonly GameHistory history = new();

    private QuizEngine Start(int count, bool isPractice = false, int seed = 1)
    {
        players.AddRange(Names.Take(count).Select(n => new Player { Name = n }));
        return QuizEngine.Start(() => players, history, new Random(seed), () => now, isPractice);
    }

    private static void GoTo(QuizEngine quiz, QuizRound round, QuizPhase phase)
    {
        for (var i = 0; i < 300 && (quiz.Round != round || quiz.State.Phase != phase); i++)
        {
            quiz.Next();
        }
        Assert.Equal((round, phase), (quiz.Round, quiz.State.Phase));
        // Skipping the betting round loses everybody their bet.
        quiz.State.Teams.ForEach(t => t.Score = 0);
    }

    private static Turn TurnFor(QuizEngine quiz, int team) => quiz.State.Turns.First(t => t.TeamId == quiz.State.Teams[team].Id);

    private static Player Answerer(QuizEngine quiz, Turn turn) => quiz.Players.First(p => quiz.TurnOf(p.Id) == turn && quiz.IsAnswerer(turn, p.Id));

    private static Player Lead(QuizEngine quiz, Turn turn) => quiz.Players.First(p => p.Id == turn.LeadId);

    private static int Wrong(Turn turn) => (turn.Question!.Correct + 1) % turn.Question.Options.Count;

    private static string Json(object? view) => JsonSerializer.Serialize(view, GameService.Json);

    [Theory]
    [InlineData(4, 2, 2)]
    [InlineData(5, 2, 3)]
    [InlineData(9, 4, 3)]
    [InlineData(10, 5, 2)]
    public void Everybody_gets_a_partner(int count, int teams, int biggest)
    {
        var quiz = Start(count);
        Assert.Equal(teams, quiz.Teams.Count);
        Assert.Equal(biggest, quiz.Teams.Max(t => t.MemberIds.Count));
        Assert.Equal(count, quiz.Teams.SelectMany(t => t.MemberIds).Distinct().Count());
    }

    [Fact]
    public void The_host_can_swap_people_until_the_quiz_starts()
    {
        var quiz = Start(4);
        var (one, other) = (quiz.State.Teams[0].MemberIds[0], quiz.State.Teams[1].MemberIds[1]);
        Assert.Null(quiz.Swap(one, other));
        Assert.Contains(other, quiz.State.Teams[0].MemberIds);
        Assert.Contains(one, quiz.State.Teams[1].MemberIds);
        Assert.NotNull(quiz.Swap(quiz.State.Teams[0].MemberIds[0], quiz.State.Teams[0].MemberIds[1]));
        quiz.Next();
        Assert.NotNull(quiz.Swap(one, other));
        Assert.NotNull(quiz.Shuffle());
    }

    [Fact]
    public void Each_partner_only_gets_half_of_a_split_question()
    {
        var quiz = Start(6);
        GoTo(quiz, QuizRound.SplitScreen, QuizPhase.Question);
        var turn = TurnFor(quiz, 0);
        var question = turn.Question!;
        var (lead, answerer) = (Json(new QuizViews(quiz).ForPlayer(Lead(quiz, turn))), Json(new QuizViews(quiz).ForPlayer(Answerer(quiz, turn))));
        var text = Json(question.Text).Trim('"');
        var option = Json(question.Options[question.Correct]).Trim('"');
        Assert.Contains(text, lead);
        Assert.DoesNotContain($"\"text\":\"{option}\"", lead);
        Assert.Contains($"\"text\":\"{option}\"", answerer);
        Assert.DoesNotContain(text, answerer);
        Assert.DoesNotContain(text, Json(new QuizViews(quiz).Tv()));
        Assert.Contains("\"correct\":null", answerer);
        Assert.NotNull(quiz.LockIn(Lead(quiz, turn), 0));
        Assert.Contains(option, Json(new QuizViews(quiz).ForHost(new HashSet<string>(), false)));
    }

    [Fact]
    public void Right_answers_score_and_the_fastest_gets_a_bonus()
    {
        var quiz = Start(6);
        GoTo(quiz, QuizRound.SplitScreen, QuizPhase.Question);
        now = now.AddSeconds(5);
        quiz.LockIn(Answerer(quiz, TurnFor(quiz, 1)), TurnFor(quiz, 1).Question!.Correct);
        now = now.AddSeconds(5);
        quiz.LockIn(Answerer(quiz, TurnFor(quiz, 0)), TurnFor(quiz, 0).Question!.Correct);
        Assert.False(quiz.Tick());
        quiz.LockIn(Answerer(quiz, TurnFor(quiz, 2)), Wrong(TurnFor(quiz, 2)));
        Assert.True(quiz.Tick());
        Assert.Equal(QuizPhase.Reveal, quiz.State.Phase);
        Assert.Contains("\"correct\":null", Json(new QuizViews(quiz).Tv()));
        now = now.AddSeconds(5);
        Assert.True(quiz.Tick());
        Assert.Equal([100, 150, 0], quiz.State.Teams.Select(t => t.Score));
    }

    [Fact]
    public void The_nearest_average_wins()
    {
        var quiz = Start(4);
        GoTo(quiz, QuizRound.NearestWins, QuizPhase.Question);
        var answer = TurnFor(quiz, 0).NumberQuestion!.Answer;
        var (near, far) = (quiz.Members(quiz.State.Teams[0]), quiz.Members(quiz.State.Teams[1]));
        quiz.Guess(near[0], answer - 10);
        quiz.Guess(near[1], answer + 12);
        quiz.Guess(far[0], answer);
        quiz.Guess(far[1], answer + 40);
        quiz.Next();
        quiz.Next();
        Assert.Equal([300, 0], quiz.State.Teams.Select(t => t.Score));
    }

    [Fact]
    public void Rivals_can_buzz_a_describer_and_the_guesser_never_sees_the_word()
    {
        var quiz = Start(4);
        GoTo(quiz, QuizRound.DontSayIt, QuizPhase.Describe);
        var describer = players.First(p => p.Id == quiz.DescriberId);
        var guesser = quiz.Members(quiz.TeamOf(describer.Id)!).First(p => p != describer);
        var rival = players.First(p => quiz.TeamOf(p.Id) != quiz.TeamOf(describer.Id));
        var word = $"\"word\":{Json(quiz.CurrentCard!.Word)}";
        Assert.Contains(word, Json(new QuizViews(quiz).ForPlayer(describer)));
        Assert.Contains(word, Json(new QuizViews(quiz).ForPlayer(rival)));
        Assert.DoesNotContain(word, Json(new QuizViews(quiz).ForPlayer(guesser)));
        Assert.DoesNotContain(word, Json(new QuizViews(quiz).Tv()));
        Assert.NotNull(quiz.Buzz(guesser, 1));
        Assert.Null(quiz.FinishCard(describer, 1, true));
        quiz.FinishCard(describer, 1, true);
        Assert.Equal(100, quiz.TeamOf(describer.Id)!.Score);
        Assert.Null(quiz.Buzz(rival, 2));
        Assert.Equal(CardResult.Buzzed, quiz.State.Cards[1].Result);
        Assert.Equal(100, quiz.TeamOf(describer.Id)!.Score);
    }

    [Fact]
    public void A_bet_is_won_or_lost_on_the_other_half()
    {
        var quiz = Start(4);
        GoTo(quiz, QuizRound.BackYourPartner, QuizPhase.Stake);
        var (one, two) = (TurnFor(quiz, 0), TurnFor(quiz, 1));
        Assert.DoesNotContain($"\"topic\":\"{one.Question!.Topic}\"", Json(new QuizViews(quiz).Tv()));
        Assert.NotNull(quiz.Bet(Answerer(quiz, one), 300));
        quiz.Bet(Lead(quiz, one), 300);
        quiz.Bet(Lead(quiz, two), 200);
        Assert.True(quiz.Tick());
        quiz.LockIn(Answerer(quiz, one), one.Question.Correct);
        quiz.LockIn(Answerer(quiz, two), Wrong(two));
        quiz.Next();
        quiz.Next();
        Assert.Equal([300, -200], quiz.State.Teams.Select(t => t.Score));
    }

    [Fact]
    public void Great_minds_must_both_be_right()
    {
        var quiz = Start(4);
        GoTo(quiz, QuizRound.Snap, QuizPhase.Question);
        var (one, two) = (TurnFor(quiz, 0), TurnFor(quiz, 1));
        quiz.Members(quiz.State.Teams[0]).ForEach(p => quiz.LockIn(p, one.Question!.Correct));
        var others = quiz.Members(quiz.State.Teams[1]);
        quiz.LockIn(others[0], two.Question!.Correct);
        quiz.LockIn(others[1], Wrong(two));
        quiz.Next();
        quiz.Next();
        Assert.Equal([200, 0], quiz.State.Teams.Select(t => t.Score));
    }

    [Fact]
    public void Saboteurs_score_when_their_victims_get_it_wrong()
    {
        var quiz = Start(6);
        GoTo(quiz, QuizRound.Sabotage, QuizPhase.Pick);
        foreach (var team in quiz.State.Teams)
        {
            var chooser = quiz.Members(team)[0];
            var victim = quiz.VictimOf(chooser.Id)!;
            Assert.NotEqual(team.Id, victim.TeamId);
            Assert.Null(quiz.ChooseTopic(chooser, victim.Topics[0]));
        }
        Assert.True(quiz.Tick());
        Assert.All(quiz.State.Turns, t => Assert.Equal(t.Topic, t.Question!.Topic));
        var survivor = TurnFor(quiz, 0);
        quiz.LockIn(Answerer(quiz, survivor), survivor.Question!.Correct);
        quiz.Next();
        quiz.Next();
        foreach (var team in quiz.State.Teams)
        {
            var victim = quiz.State.Turns.First(t => t.SaboteurId == team.Id);
            Assert.Equal((team.Id == survivor.TeamId ? 200 : 0) + (victim == survivor ? 0 : 100), team.Score);
        }
    }

    [Fact]
    public void The_final_changes_heads_after_a_mistake_or_three_in_a_row()
    {
        var quiz = Start(4);
        GoTo(quiz, QuizRound.Final, QuizPhase.Dash);
        var dash = quiz.State.Dashes[0];
        var first = players.First(p => p.Id == quiz.RunnerOf(dash));
        var second = quiz.Members(quiz.TeamOf(first.Id)!).First(p => p != first);
        for (var i = 0; i < 3; i++)
        {
            quiz.AnswerDash(first, i, dash.Statements[i].IsTrue);
        }
        Assert.Equal(second.Id, quiz.RunnerOf(dash));
        quiz.AnswerDash(first, 3, dash.Statements[3].IsTrue);
        Assert.Equal(3, dash.Position);
        quiz.AnswerDash(second, 3, !dash.Statements[3].IsTrue);
        Assert.Equal(first.Id, quiz.RunnerOf(dash));
        Assert.Equal((150, 3, 1), (quiz.TeamOf(first.Id)!.Score, dash.Right, dash.Wrong));
    }

    [Fact]
    public void The_host_can_overrule_and_skip()
    {
        var quiz = Start(4);
        quiz.Adjust(quiz.State.Teams[0].Id, 100);
        Assert.Equal(100, quiz.State.Teams[0].Score);
        GoTo(quiz, QuizRound.SplitScreen, QuizPhase.Question);
        quiz.LockIn(Answerer(quiz, TurnFor(quiz, 1)), TurnFor(quiz, 1).Question!.Correct);
        Assert.Null(quiz.Skip());
        Assert.Equal((2, 0), (quiz.State.Number, quiz.State.Teams[1].Score));
    }

    [Fact]
    public void Somebody_joining_late_splits_the_team_of_three()
    {
        var quiz = Start(5);
        quiz.Next();
        players.Add(new Player { Name = "Late" });
        Assert.True(quiz.Tick());
        Assert.Equal([2, 2, 2], quiz.Teams.Select(t => t.MemberIds.Count));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(10)]
    public void A_whole_game_survives_people_leaving_and_every_screen_can_be_drawn(int count)
    {
        var quiz = Start(count);
        var seen = new HashSet<QuizPhase>();
        for (var i = 0; i < 400 && quiz.State.Phase != QuizPhase.Winner; i++)
        {
            seen.Add(quiz.State.Phase);
            if (i == 30)
            {
                players.RemoveAt(0);
            }
            var views = new QuizViews(quiz);
            Json(views.Tv());
            Json(views.ForHost(players.Select(p => p.Id).ToHashSet(), true));
            players.ForEach(p => Json(views.ForPlayer(p)));
            quiz.State = JsonSerializer.Deserialize<QuizState>(Json(quiz.State), GameService.Json)!;
            quiz.Next();
        }
        Assert.Equal(QuizPhase.Winner, quiz.State.Phase);
        Assert.Contains(QuizPhase.Scores, seen);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(6)]
    public void The_practice_covers_every_round_with_nobody_or_somebody_there(int real)
    {
        var state = new GameState();
        state.Players.AddRange(Names.Take(real).Select(n => new Player { Name = n }));
        PretendPlayers.FillSeats(state, QuizEngine.MinPlayers, QuizEngine.MinPlayers);
        Assert.Equal(Math.Max(4, real), state.Players.Count);
        players.AddRange(state.Players);
        var random = new Random(3);
        var quiz = QuizEngine.Start(() => players, history, random, () => now, true);
        var pretend = new PretendPlayers(random);
        var murder = new GameEngine(Bots.Content, history, random) { State = state };
        var rounds = new HashSet<QuizRound>();
        for (var i = 0; i < 3000 && quiz.State.Phase != QuizPhase.PracticeOver; i++)
        {
            rounds.Add(quiz.Round);
            now = now.AddSeconds(0.5);
            pretend.Act(murder, null, quiz);
            if (!quiz.Tick() && !quiz.HasTimer && (quiz.State.Phase != QuizPhase.Reveal || quiz.State.IsShown))
            {
                quiz.Next();
            }
        }
        Assert.Equal(QuizPhase.PracticeOver, quiz.State.Phase);
        Assert.Equal(QuizEngine.Rounds.Count, rounds.Count);
        Assert.True(real != 0 || quiz.State.Teams.Sum(t => t.Score) != 0);
        Assert.Null(quiz.Next());
        Assert.Equal((QuizPhase.Teams, false, 0), (quiz.State.Phase, quiz.State.IsPractice, quiz.State.Teams.Sum(t => t.Score)));
    }

    [Fact]
    public void One_real_person_with_a_made_up_partner_gets_both_halves()
    {
        players.Add(new Player { Name = "Dave" });
        players.AddRange(Names.Skip(1).Take(3).Select(n => new Player { Name = n, IsPretend = true }));
        var quiz = QuizEngine.Start(() => players, history, new Random(1), () => now, true);
        GoTo(quiz, QuizRound.SplitScreen, QuizPhase.Question);
        var turn = quiz.TurnOf(players[0].Id)!;
        Assert.True(quiz.IsLead(turn, players[0].Id) && quiz.IsAnswerer(turn, players[0].Id));
    }

    [Fact]
    public void The_questions_are_well_formed()
    {
        Assert.All(QuizQuestions.All, q => Assert.Equal(4, q.Wrong.Append(q.Right).Distinct().Count()));
        Assert.All(QuizQuestions.Topics, t => Assert.Equal(14, QuizQuestions.All.Count(q => q.Topic == t)));
        Assert.Equal(QuizQuestions.All.Length, QuizQuestions.All.Select(q => q.Text).Distinct().Count());
        Assert.Equal(QuizStatements.All.Length, QuizStatements.All.Select(s => s.Text).Distinct().Count());
        Assert.Equal(QuizWords.All.Length, QuizWords.All.Select(w => w.Word).Distinct().Count());
        Assert.InRange(QuizStatements.All.Count(s => s.IsTrue), QuizStatements.All.Length * 2 / 5, QuizStatements.All.Length * 3 / 5);
        Assert.All(QuizWords.All, w => Assert.Equal(4, w.Banned.Length));
    }

    [Fact]
    public void Two_games_running_do_not_repeat_a_question()
    {
        var quiz = Start(10);
        for (var i = 0; i < 400 && quiz.State.Phase != QuizPhase.Winner; i++)
        {
            quiz.Next();
        }
        quiz.Next();
        for (var i = 0; i < 400 && quiz.State.Phase != QuizPhase.Winner; i++)
        {
            quiz.Next();
        }
        Assert.All(QuizQuestions.All, q => Assert.InRange(history.Uses.GetValueOrDefault("quiz:" + q.Text), 0, 1));
        Assert.All(QuizNumbers.All, q => Assert.InRange(history.Uses.GetValueOrDefault("quiz:" + q.Text), 0, 1));
    }
}
