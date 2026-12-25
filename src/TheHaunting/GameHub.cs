using System.Net;
using Microsoft.AspNetCore.SignalR;
using TheHaunting.Derby;
using TheHaunting.Game;
using TheHaunting.Museum;
using TheHaunting.Quiz;

namespace TheHaunting;

public class GameHub(GameService game) : Hub
{
    private const string NotAllowed = "Only the host can do that.";

    private bool OnThisMachine => Context.GetHttpContext()?.Connection.RemoteIpAddress is { } address && IPAddress.IsLoopback(address);

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        game.Disconnect(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    // ---------- Arriving ----------

    public void TvHello() => game.Connect(Context.ConnectionId, new Connection(Screen.Tv, null, OnThisMachine));

    public string? ShowHostPin() => OnThisMachine ? game.HostPin : null;

    public object HostLogin(string pin)
    {
        var (token, error) = game.HostLogin(pin);
        return new { token, error };
    }

    public bool HostHello(string token)
    {
        if (!game.IsHostToken(token))
        {
            return false;
        }
        game.Connect(Context.ConnectionId, new Connection(Screen.Host, null, OnThisMachine));
        return true;
    }

    public object Join(string name)
    {
        var (player, error) = game.Join(name ?? "");
        return new { token = player?.Token, error };
    }

    public object ClaimSeat(string code)
    {
        var player = game.ClaimSeat(code);
        return new { token = player?.Token, error = player == null ? "That code doesn't work. Ask the host for a new one." : null };
    }

    public bool PlayerHello(string token)
    {
        var player = game.FindByToken(token);
        if (player == null)
        {
            return false;
        }
        game.Connect(Context.ConnectionId, new Connection(Screen.Player, player.Id, OnThisMachine));
        return true;
    }

    // ---------- Players ----------

    public string? Ready() => AsPlayer((_, player) =>
    {
        player.Ready = true;
        return null;
    });

    public string? SetSimpleScreen(bool on) => AsPlayer((_, player) =>
    {
        player.IsSimple = on;
        return null;
    });

    public string? SubmitAnswers(List<string> answers) => AsPlayer((engine, player) => engine.SubmitAnswers(player, answers));

    public string? SubmitDrawing(List<List<int>> strokes) => AsPlayer((engine, player) => engine.State.Phase == Phase.Ghosts ? engine.SubmitLastWords(player, strokes) : engine.SubmitDrawing(player, strokes));

    public string? SubmitVote(string targetId) => AsPlayer((engine, player) => engine.SubmitVote(player, targetId));

    public string? SubmitNight(NightChoice choice) => AsPlayer((engine, player) => engine.SubmitNight(player, choice));

    public string? SubmitMessage(GhostMessage message) => AsPlayer((engine, player) => engine.SubmitMessage(player, message));

    public string? SubmitChoice(bool end) => AsPlayer((engine, player) => engine.SubmitChoice(player, end));

    public string? SubmitShare(string text) => AsPlayer((engine, player) => engine.SubmitShare(player, text));

    public string? AnswerCall() => AsPlayer((engine, player) => engine.AnswerCall(player));

    public string? ChooseLook(Look look) => AsRider((derby, player) => derby.ChooseLook(player, look));

    public string? HangUp() => AsPlayer((engine, player) => engine.HangUp(player));

    public string? SubmitAdvertVote(string performerId) => AsPlayer((engine, player) => engine.SubmitAdvertVote(player, performerId));

    public string? SubmitLieAnswers(List<bool> answers) => AsPlayer((engine, player) => engine.SubmitLieAnswers(player, answers));

    private string? AsPlayer(Func<GameEngine, Player, string?> change) =>
        game.GetConnection(Context.ConnectionId)?.PlayerId is { } playerId
            ? game.ChangePlayer(playerId, change)
            : "Your phone has lost its seat. Refresh the page.";

    private string? AsRider(Func<DerbyEngine, Player, string?> change) =>
        game.GetConnection(Context.ConnectionId)?.PlayerId is { } playerId
            ? game.ChangeDerby(playerId, change)
            : "Your phone has lost its seat. Refresh the page.";

    public string? SubmitLabel(string exhibitId, string text) => AsVisitor((museum, player) => museum.SubmitText(player, exhibitId, text));

    public string? SubmitSketch(string exhibitId, List<List<int>> strokes) => AsVisitor((museum, player) => museum.SubmitDrawing(player, exhibitId, strokes));

    public string? GuessLabel(string answerId) => AsVisitor((museum, player) => museum.Guess(player, answerId));

    public string? ChooseInPair(string choice) => AsVisitor((museum, player) => museum.Choose(player, choice));

    public string? Rob(string targetId) => AsVisitor((museum, player) => museum.Rob(player, targetId));

    public string? Appraise(int amount) => AsVisitor((museum, player) => museum.Appraise(player, amount));

    private string? AsVisitor(Func<MuseumEngine, Player, string?> change) =>
        game.GetConnection(Context.ConnectionId)?.PlayerId is { } playerId
            ? game.ChangeMuseum(playerId, change)
            : "Your phone has lost its seat. Refresh the page.";

    public string? LockAnswer(int option) => AsContestant((quiz, player) => quiz.LockIn(player, option));

    public string? GuessNumber(long number) => AsContestant((quiz, player) => quiz.Guess(player, number));

    public string? PlaceBet(int stake) => AsContestant((quiz, player) => quiz.Bet(player, stake));

    public string? PickTopic(string topic) => AsContestant((quiz, player) => quiz.ChooseTopic(player, topic));

    public string? FinishCard(int number, bool isGot) => AsContestant((quiz, player) => quiz.FinishCard(player, number, isGot));

    public string? BuzzCard(int number) => AsContestant((quiz, player) => quiz.Buzz(player, number));

    public string? AnswerDash(int position, bool isTrue) => AsContestant((quiz, player) => quiz.AnswerDash(player, position, isTrue));

    private string? AsContestant(Func<QuizEngine, Player, string?> change) =>
        game.GetConnection(Context.ConnectionId)?.PlayerId is { } playerId
            ? game.ChangeQuiz(playerId, change)
            : "Your phone has lost its seat. Refresh the page.";

    /// <summary>Everything a player does in Pop-up Bingo and Overloaded.</summary>
    public string? Tap(int choice) =>
        game.GetConnection(Context.ConnectionId)?.PlayerId is { } playerId
            ? game.ChangeParty(playerId, (party, player) => party.Tap(player, choice))
            : "Your phone has lost its seat. Refresh the page.";

    // ---------- Host ----------

    public string? SkipLoad() => AsHost(() => game.ChangeParty(party => party.Skip()));

    public string? ShuffleTeams() => AsHost(() => game.ChangeQuiz(quiz => quiz.Shuffle()));

    public string? SwapPlayers(string oneId, string otherId) => AsHost(() => game.ChangeQuiz(quiz => quiz.Swap(oneId, otherId)));

    public string? SkipQuestion() => AsHost(() => game.ChangeQuiz(quiz => quiz.Skip()));

    public string? AdjustScore(string teamId, int points) => AsHost(() => game.ChangeQuiz(quiz => quiz.Adjust(teamId, points)));

    public string? ChooseGame(string? gameId) => AsHost(() => game.ChooseGame(gameId));

    public string? ChooseTrack(string trackId) => AsHost(() => game.ChangeDerby(derby => derby.ChooseTrack(trackId)));

    public string? ToggleMusic() => AsHost(() => game.ToggleMusic());

    public string? ReleaseGeese() => AsHost(() => game.ChangeDerby(derby => derby.ReleaseGeese()));

    public string? RemoveLabel(string answerId) => AsHost(() => game.ChangeMuseum(museum => museum.Remove(answerId)));

    public string? SkipExhibit() => AsHost(() => game.ChangeMuseum(museum => museum.Skip()));

    public string? Next(string expected) => AsHost(() => game.Next(expected));

    public string? StartTutorial() => AsHost(() => game.StartTutorial());

    public string? Back() => AsHost(game.Back);

    public string? TogglePause() => AsHost(() => game.TogglePause());

    public string? AddTime(int seconds) => AsHost(() => game.AddTime(seconds));

    public string? RingPhone() => AsHost(() => game.Change(e => e.RingPhone()));

    public string? StartLieDetector(string playerId) => AsHost(() => game.Change(e => e.StartLieDetector(playerId)));

    public string? RemovePlayer(string playerId) => AsHost(() => game.RemovePlayer(playerId));

    public string? RenamePlayer(string playerId, string name) => AsHost(() => game.ChangePlayer(playerId, (engine, player) => engine.Rename(player, name ?? "")));

    public string? SetSimpleFor(string playerId, bool on) => AsHost(() => game.ChangePlayer(playerId, (_, player) =>
    {
        player.IsSimple = on;
        return null;
    }));

    public string? SetSimpleForAll(bool on) => AsHost(e => e.State.Players.ForEach(p => p.IsSimple = on));

    public string? RemoveShare(string shareId) => AsHost(e => e.RemoveShare(shareId));

    public string? SetVolume(int percent) => AsHost(() => game.SetVolume(percent));

    public string? RemovePhoto(string playerId, bool askForRetake) => AsHost(() => game.RemovePhoto(playerId, askForRetake));

    public string? NewGame() => AsHost(game.NewGame);

    public string? ChooseEpisode(string? episodeId) => AsHost(e =>
        e.State.EpisodeChoice = e.Content.Episodes.Any(x => x.Id == episodeId) ? episodeId : null);

    public string? EndShow() => AsHost(() => game.Change(e => e.EndShow()));

    public string? ChooseMurderers(List<string> playerIds, int? count) => AsHost(() => game.Change(e => e.ChooseMurderers(playerIds, count)));

    public string? CreateSeatCode(string playerId) => IsHost ? game.CreateSeatCode(playerId) : null;

    public string? Resume() => AsHost(() => Run(game.Resume));

    public string? EndSession() => AsHost(() => Run(game.EndSession));

    public string? ResetHistory() => AsHost(() => Run(game.ResetHistory));

    private bool IsHost => game.GetConnection(Context.ConnectionId)?.Screen == Screen.Host;

    private string? AsHost(Func<string?> action) => IsHost ? action() : NotAllowed;

    private string? AsHost(Action<GameEngine> change) => AsHost(() => game.Change(engine =>
    {
        change(engine);
        return null;
    }));

    private static string? Run(Action action)
    {
        action();
        return null;
    }
}
