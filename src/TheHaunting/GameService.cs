using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
using TheHaunting.Derby;
using TheHaunting.Game;
using TheHaunting.Museum;
using TheHaunting.Party;
using TheHaunting.Quiz;

namespace TheHaunting;

public enum Screen { Tv, Host, Player }

/// <summary>A game on the main menu.</summary>
public record MenuItem(string Id, string Title, string Tagline, int MinPlayers);

public record Connection(Screen Screen, string? PlayerId, bool OnThisMachine);

/// <summary>Owns the running game: one lock around every change, then save and send each screen its view.</summary>
public class GameService : BackgroundService
{
    private const string MurderId = "broadcast";
    private const string DerbyId = "derby";
    private const string MuseumId = "museum";
    private const string QuizId = "quiz";

    private static readonly MenuItem[] Menu =
    [
        new(MurderId, "The Last Broadcast", "Find the murderers before the show ends.", GameEngine.MinPlayers),
        new(DerbyId, "The Derby", "Ridiculous races on ridiculous tracks.", DerbyEngine.MinPlayers),
        new(MuseumId, "The Museum of You", "Spot the truth. Fake the rest.", MuseumEngine.MinPlayers),
        new(QuizId, "Two Heads", "A quiz for pairs with half a brain each.", QuizEngine.MinPlayers),
        new(BingoGame.GameId, "Pop-up Bingo", "Where every number is a star.", BingoGame.Fewest),
        new(OverloadedGame.GameId, "Overloaded", "Which weighs more? Stay on deck to win.", OverloadedGame.Fewest)
    ];

    private const int MaxWrongPins = 5;
    private static readonly TimeSpan PinLockout = TimeSpan.FromSeconds(30);

    /// <summary>Long enough for the TV to act out each vote before the next one arrives.</summary>
    private static readonly TimeSpan RevealPause = TimeSpan.FromSeconds(4.5);

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly Lock gate = new();
    private readonly IHubContext<GameHub> hub;
    private readonly GameHistory history;
    private readonly GameEngine engine;
    private readonly PretendPlayers pretend = new(new Random());
    private readonly ViewBuilder views;
    private readonly string dataFolder;
    private readonly string photoFolder;
    private HostAccess access;
    private readonly Dictionary<string, Connection> connections = [];
    private readonly Dictionary<string, string> seatCodes = [];
    private List<string> undo;
    /// <summary>Null unless the derby is being played. The players always belong to the lobby.</summary>
    private DerbyEngine? derby;
    /// <summary>Null unless the museum is open.</summary>
    private MuseumEngine? museum;
    /// <summary>Null unless the quiz is being played.</summary>
    private QuizEngine? quiz;
    /// <summary>Null unless one of the one-tap games is being played.</summary>
    private IPartyGame? party;
    private bool awaitingResume;
    private bool hostHasConnected;
    private int volume = 70;
    private bool musicOff;
    private int wrongPins;
    private DateTime pinLockedUntil;

    public GameService(IHubContext<GameHub> hub, ContentLibrary content, GameSettings settings)
    {
        this.hub = hub;
        JoinUrl = settings.JoinUrl;
        dataFolder = settings.DataFolder;
        photoFolder = Path.Combine(dataFolder, "photos");
        Directory.CreateDirectory(photoFolder);
        history = Load<GameHistory>("history.json") ?? new GameHistory();
        access = Load<HostAccess>("host.json") ?? new HostAccess(RandomNumberGenerator.GetInt32(1000, 10000).ToString(), Guid.NewGuid().ToString("N"));
        Save("host.json", access);
        engine = new GameEngine(content, history, new Random());
        views = new ViewBuilder(engine);
        undo = Load<List<string>>("undo.json") ?? [];
        var saved = Load<GameState>("session.json");
        if (saved is { Players.Count: > 0 })
        {
            engine.State = saved;
            if (Load<DerbyState>("derby.json") is { } savedDerby)
            {
                derby = new DerbyEngine(savedDerby, () => engine.State.Players, new Random());
                derby.Pause();
            }
            if (Load<MuseumState>("museum.json") is { } savedMuseum)
            {
                museum = new MuseumEngine(savedMuseum, () => engine.State.Players, history, new Random());
                museum.Pause();
            }
            if (Load<QuizState>("quiz.json") is { } savedQuiz)
            {
                quiz = new QuizEngine(savedQuiz, () => engine.State.Players, history, new Random());
                quiz.Pause();
            }
            if (Load<SavedParty>("party.json") is { } savedParty && IsPartyGame(savedParty.Id))
            {
                party = NewPartyGame(savedParty.Id, false);
                party.Restore(savedParty.State);
                party.Pause();
            }
            // Closing the game at the main menu interrupts nothing, so go straight back to it.
            awaitingResume = saved.Phase != Phase.Lobby || derby != null || museum != null || quiz != null || party != null;
        }
    }

    public string JoinUrl { get; }

    // ---------- Connections ----------

    public void Connect(string connectionId, Connection connection)
    {
        lock (gate)
        {
            connections[connectionId] = connection;
            hostHasConnected |= connection.Screen == Screen.Host;
        }
        Broadcast();
    }

    public void Disconnect(string connectionId)
    {
        lock (gate)
        {
            connections.Remove(connectionId);
        }
        Broadcast();
    }

    public Connection? GetConnection(string connectionId)
    {
        lock (gate)
        {
            return connections.GetValueOrDefault(connectionId);
        }
    }

    public Player? FindByToken(string token)
    {
        lock (gate)
        {
            return engine.State.Players.FirstOrDefault(p => p.Token == token);
        }
    }

    public (string? Token, string? Error) HostLogin(string pin)
    {
        lock (gate)
        {
            if (DateTime.UtcNow < pinLockedUntil)
            {
                return (null, "Too many wrong tries. Wait 30 seconds.");
            }
            if (pin == access.Pin)
            {
                wrongPins = 0;
                HandOverHosting();
                return (access.Token, null);
            }
            wrongPins++;
            if (wrongPins >= MaxWrongPins)
            {
                wrongPins = 0;
                pinLockedUntil = DateTime.UtcNow + PinLockout;
            }
            return (null, "That's not the PIN. Press H on the TV screen to see it.");
        }
    }

    /// <summary>Only one tablet is in charge at a time, and each PIN works once, so nobody can use one they saw on the TV.</summary>
    private void HandOverHosting()
    {
        access = new HostAccess(RandomNumberGenerator.GetInt32(1000, 10000).ToString(), Guid.NewGuid().ToString("N"));
        Save("host.json", access);
        foreach (var old in connections.Where(c => c.Value.Screen == Screen.Host).Select(c => c.Key).ToList())
        {
            connections.Remove(old);
            _ = hub.Clients.Client(old).SendAsync("seatLost");
        }
    }

    public string? ToggleMusic()
    {
        lock (gate)
        {
            musicOff = !musicOff;
        }
        Broadcast();
        return null;
    }

    public string? SetVolume(int percent)
    {
        lock (gate)
        {
            volume = Math.Clamp(percent, 0, 100);
        }
        Broadcast();
        return null;
    }

    public bool IsHostToken(string token) => token == access.Token;

    public string HostPin => access.Pin;

    // ---------- Changing the game ----------

    /// <summary>Runs a change and returns null, or the message explaining why it was refused.</summary>
    public string? Change(Func<GameEngine, string?> change)
    {
        string? error;
        lock (gate)
        {
            if (awaitingResume)
            {
                return "The host hasn't resumed the game yet.";
            }
            error = change(engine);
            if (error == null)
            {
                SaveSession();
            }
        }
        if (error == null)
        {
            Broadcast();
        }
        return error;
    }

    public string? ChangePlayer(string playerId, Func<GameEngine, Player, string?> change) =>
        Change(e => e.Find(playerId) is { } player ? change(e, player) : "You're no longer in this game.");

    public (Player? Player, string? Error) Join(string name)
    {
        Player? player = null;
        var error = Change(e =>
        {
            (player, var refusal) = e.Join(name);
            return refusal;
        });
        return (player, error);
    }

    /// <param name="expected">The step the host was looking at, so a double tap can't skip a phase.</param>
    public string? Next(string expected) => Change(e =>
    {
        if (derby != null)
        {
            return NextInDerby(derby, expected);
        }
        if (museum != null)
        {
            return NextInMuseum(museum, expected);
        }
        if (quiz != null)
        {
            return NextInQuiz(quiz, expected);
        }
        if (party != null)
        {
            return NextInParty(party, expected);
        }
        if (expected != e.Step)
        {
            return null;
        }
        if (e.State.Phase == Phase.Lobby && e.State.GameChoice != MurderId)
        {
            return e.State.GameChoice switch
            {
                DerbyId => StartDerby(e),
                MuseumId => StartMuseum(e),
                QuizId => StartQuiz(e),
                { } id when IsPartyGame(id) => StartParty(e, id),
                _ => "Choose a game first."
            };
        }
        var before = JsonSerializer.Serialize(e.State, Json);
        var error = e.Next();
        if (error == null)
        {
            undo.Add(before);
            undo = undo.TakeLast(15).ToList();
            Save("history.json", history);
        }
        return error;
    });

    private string? StartDerby(GameEngine e, bool isPractice = false)
    {
        if (!isPractice && e.State.Players.Count < DerbyEngine.MinPlayers)
        {
            return $"You need at least {DerbyEngine.MinPlayers} players.";
        }
        derby = isPractice ? DerbyEngine.StartPractice(() => engine.State.Players, new Random()) : DerbyEngine.Start(() => engine.State.Players, new Random());
        undo.Clear();
        return null;
    }

    private string? NextInDerby(DerbyEngine race, string expected)
    {
        if (expected != race.Step)
        {
            return null;
        }
        if (race.State is { IsPractice: true, Phase: DerbyPhase.Result })
        {
            return EndPractice(race.Next, DerbyEngine.MinPlayers);
        }
        undo.Add(JsonSerializer.Serialize(race.State, Json));
        undo = undo.TakeLast(15).ToList();
        return race.Next();
    }

    /// <summary>The made-up players go home. With enough real ones it goes straight on to the real game, and otherwise back to the menu.</summary>
    private string? EndPractice(Func<string?> startForReal, int needed)
    {
        undo.Clear();
        PretendPlayers.Leave(engine.State);
        if (engine.State.Players.Count >= needed)
        {
            return startForReal();
        }
        derby = null;
        museum = null;
        quiz = null;
        party = null;
        return null;
    }

    private string? StartMuseum(GameEngine e, bool isPractice = false)
    {
        if (isPractice)
        {
            PretendPlayers.FillSeats(e.State, MuseumEngine.MinPlayersForDoubleAct);
        }
        if (e.State.Players.Count < MuseumEngine.MinPlayers)
        {
            return $"You need at least {MuseumEngine.MinPlayers} players.";
        }
        museum = MuseumEngine.Start(() => engine.State.Players, history, new Random(), isPractice: isPractice);
        undo.Clear();
        return null;
    }

    private string? NextInMuseum(MuseumEngine visit, string expected)
    {
        if (expected != visit.Step)
        {
            return null;
        }
        if (visit.State.Phase == MuseumPhase.PracticeOver)
        {
            return EndPractice(visit.Next, MuseumEngine.MinPlayers);
        }
        var before = JsonSerializer.Serialize(visit.State, Json);
        var error = visit.Next();
        if (error == null)
        {
            undo.Add(before);
            undo = undo.TakeLast(15).ToList();
            Save("history.json", history);
        }
        return error;
    }

    public string? ChangeMuseum(string playerId, Func<MuseumEngine, Player, string?> change) => ChangePlayer(playerId, (_, player) => museum == null ? MuseumClosed : change(museum, player));

    public string? ChangeMuseum(Func<MuseumEngine, string?> change) => Change(_ => museum == null ? MuseumClosed : change(museum));

    private const string MuseumClosed = "The museum has closed.";

    private string? StartQuiz(GameEngine e, bool isPractice = false)
    {
        if (isPractice)
        {
            PretendPlayers.FillSeats(e.State, QuizEngine.MinPlayers, QuizEngine.MinPlayers);
        }
        if (e.State.Players.Count < QuizEngine.MinPlayers)
        {
            return $"You need at least {QuizEngine.MinPlayers} players.";
        }
        quiz = QuizEngine.Start(() => engine.State.Players, history, new Random(), isPractice: isPractice);
        undo.Clear();
        return null;
    }

    private string? NextInQuiz(QuizEngine experiment, string expected)
    {
        if (expected != experiment.Step)
        {
            return null;
        }
        if (experiment.State.Phase == QuizPhase.PracticeOver)
        {
            return EndPractice(experiment.Next, QuizEngine.MinPlayers);
        }
        var before = JsonSerializer.Serialize(experiment.State, Json);
        var error = experiment.Next();
        if (error == null)
        {
            undo.Add(before);
            undo = undo.TakeLast(15).ToList();
            Save("history.json", history);
        }
        return error;
    }

    public string? ChangeQuiz(string playerId, Func<QuizEngine, Player, string?> change) => ChangePlayer(playerId, (_, player) => quiz == null ? QuizOver : change(quiz, player));

    public string? ChangeQuiz(Func<QuizEngine, string?> change) => Change(_ => quiz == null ? QuizOver : change(quiz));

    private const string QuizOver = "The quiz is over.";

    // ---------- Pop-up Bingo and Overloaded ----------

    private static bool IsPartyGame(string? id) => id is BingoGame.GameId or OverloadedGame.GameId;

    private IPartyGame NewPartyGame(string id, bool isPractice) => id == BingoGame.GameId
        ? BingoGame.Start(() => engine.State.Players, history, new Random(), isPractice: isPractice)
        : OverloadedGame.Start(() => engine.State.Players, history, new Random(), isPractice: isPractice);

    private string? StartParty(GameEngine e, string id, bool isPractice = false)
    {
        var needed = Menu.First(g => g.Id == id).MinPlayers;
        if (isPractice)
        {
            PretendPlayers.FillSeats(e.State, needed);
        }
        if (e.State.Players.Count < needed)
        {
            return $"You need at least {needed} players.";
        }
        party = NewPartyGame(id, isPractice);
        undo.Clear();
        return null;
    }

    private string? NextInParty(IPartyGame game, string expected)
    {
        if (expected != game.Step)
        {
            return null;
        }
        if (game.IsPracticeOver)
        {
            return EndPractice(game.Next, game.MinPlayers);
        }
        var before = game.Save();
        var error = game.Next();
        if (error == null)
        {
            undo.Add(before);
            undo = undo.TakeLast(15).ToList();
            Save("history.json", history);
        }
        return error;
    }

    public string? ChangeParty(string playerId, Func<IPartyGame, Player, string?> change) => ChangePlayer(playerId, (_, player) => party == null ? PartyOver : change(party, player));

    public string? ChangeParty(Func<IPartyGame, string?> change) => Change(_ => party == null ? PartyOver : change(party));

    private const string PartyOver = "That game is over.";

    /// <summary>True while a game with its own rules is running, rather than The Last Broadcast.</summary>
    private bool IsOtherGameRunning => derby != null || museum != null || quiz != null || party != null;

    public string? ChooseGame(string? gameId) => Change(e =>
    {
        if (e.State.Phase != Phase.Lobby || IsOtherGameRunning)
        {
            return "Finish this game first.";
        }
        e.State.GameChoice = Menu.Any(g => g.Id == gameId) ? gameId : null;
        return null;
    });

    public string? ChangeDerby(string playerId, Func<DerbyEngine, Player, string?> change) => ChangePlayer(playerId, (_, player) => derby == null ? "The derby is over." : change(derby, player));

    public string? ChangeDerby(Func<DerbyEngine, string?> change) => Change(_ => derby == null ? "The derby is over." : change(derby));

    public string? TogglePause() => Change(e =>
    {
        if (derby != null)
        {
            derby.TogglePause();
        }
        else if (museum != null)
        {
            museum.TogglePause();
        }
        else if (quiz != null)
        {
            quiz.TogglePause();
        }
        else if (party != null)
        {
            party.TogglePause();
        }
        else
        {
            e.TogglePause();
        }
        return null;
    });

    public string? AddTime(int seconds) => Change(e =>
    {
        if (museum != null)
        {
            museum.AddTime(seconds);
        }
        else if (quiz != null)
        {
            quiz.AddTime(seconds);
        }
        else if (derby == null && party == null)
        {
            e.AddTime(seconds);
        }
        return null;
    });

    public string? StartTutorial() => Change(e =>
    {
        if (IsOtherGameRunning)
        {
            return "Finish this game first.";
        }
        if (e.State is { Phase: Phase.Lobby, GameChoice: DerbyId or MuseumId or QuizId })
        {
            return e.State.GameChoice switch
            {
                DerbyId => StartDerby(e, true),
                MuseumId => StartMuseum(e, true),
                _ => StartQuiz(e, true)
            };
        }
        if (e.State.Phase == Phase.Lobby && IsPartyGame(e.State.GameChoice))
        {
            return StartParty(e, e.State.GameChoice!, true);
        }
        if (e.State.Phase == Phase.Lobby)
        {
            PretendPlayers.FillSeats(e.State, GameEngine.MinTutorialPlayers);
        }
        var error = e.StartTutorial();
        if (error == null)
        {
            undo.Clear();
        }
        return error;
    });

    public string? Back() => Change(e =>
    {
        if (undo.Count == 0)
        {
            return "There's nothing to go back to.";
        }
        if (derby != null)
        {
            derby.State = JsonSerializer.Deserialize<DerbyState>(undo[^1], Json)!;
            undo.RemoveAt(undo.Count - 1);
            derby.RestartClock();
            return null;
        }
        if (museum != null)
        {
            museum.State = JsonSerializer.Deserialize<MuseumState>(undo[^1], Json)!;
            undo.RemoveAt(undo.Count - 1);
            museum.RestartClock();
            return null;
        }
        if (quiz != null)
        {
            quiz.State = JsonSerializer.Deserialize<QuizState>(undo[^1], Json)!;
            undo.RemoveAt(undo.Count - 1);
            quiz.RestartClock();
            return null;
        }
        if (party != null)
        {
            party.Restore(undo[^1]);
            undo.RemoveAt(undo.Count - 1);
            return null;
        }
        var earlier = JsonSerializer.Deserialize<GameState>(undo[^1], Json)!;
        undo.RemoveAt(undo.Count - 1);
        foreach (var player in earlier.Players)
        {
            if (e.Find(player.Id) is { } current)
            {
                player.Token = current.Token;
                player.PhotoVersion = current.PhotoVersion;
                player.RetakeRequested = current.RetakeRequested;
                player.IsSimple = current.IsSimple;
            }
        }
        e.State = earlier;
        return null;
    });

    public string? NewGame() => Change(e =>
    {
        if (IsOtherGameRunning)
        {
            derby = null;
            museum = null;
            quiz = null;
            party = null;
            undo.Clear();
            PretendPlayers.Leave(e.State);
            e.State.GameChoice = null;
            return null;
        }
        foreach (var leaver in e.State.Players.Where(p => p.Fate == Fate.Left))
        {
            File.Delete(PhotoPath(leaver.Id));
        }
        DeleteAuditions();
        e.NewGame();
        undo.Clear();
        Save("history.json", history);
        return null;
    });

    public string? RemovePlayer(string playerId) => Change(e =>
    {
        var inLobby = e.State.Phase == Phase.Lobby;
        e.RemovePlayer(playerId);
        if (inLobby)
        {
            if (!IsOtherGameRunning)
            {
                undo.Clear();
            }
            File.Delete(PhotoPath(playerId));
        }
        return null;
    });

    public void Resume()
    {
        lock (gate)
        {
            awaitingResume = false;
        }
        Broadcast();
    }

    /// <summary>Deletes everyone's photos and the saved game. The history of used stories is kept.</summary>
    public void EndSession()
    {
        lock (gate)
        {
            foreach (var photo in Directory.GetFiles(photoFolder, "*.jpg"))
            {
                File.Delete(photo);
            }
            engine.State = new GameState();
            derby = null;
            museum = null;
            quiz = null;
            party = null;
            undo.Clear();
            seatCodes.Clear();
            awaitingResume = false;
            SaveSession();
        }
        Broadcast();
    }

    public void ResetHistory()
    {
        lock (gate)
        {
            history.Uses.Clear();
            history.LastGameId = null;
            history.LastWinner = null;
            history.LastWinnerNames.Clear();
            Save("history.json", history);
        }
    }

    // ---------- Moving a seat to another phone ----------

    public string CreateSeatCode(string playerId)
    {
        lock (gate)
        {
            string code;
            do
            {
                code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            }
            while (!seatCodes.TryAdd(code, playerId));
            return code;
        }
    }

    public Player? ClaimSeat(string code)
    {
        Player? player = null;
        Change(e =>
        {
            if (!seatCodes.Remove(code, out var playerId))
            {
                return "Unknown code";
            }
            player = e.Find(playerId);
            if (player != null)
            {
                player.Token = Guid.NewGuid().ToString("N");
                foreach (var old in connections.Where(c => c.Value.PlayerId == playerId).Select(c => c.Key).ToList())
                {
                    connections.Remove(old);
                    _ = hub.Clients.Client(old).SendAsync("seatLost");
                }
            }
            return null;
        });
        return player;
    }

    // ---------- Photos ----------

    public string PhotoPath(string playerId) => Path.Combine(photoFolder, playerId + ".jpg");

    public bool HasPlayer(string playerId)
    {
        lock (gate)
        {
            return engine.Find(playerId) != null;
        }
    }

    private string AuditionPath(string playerId) => Path.Combine(photoFolder, playerId + "-audition.jpg");

    private void DeleteAuditions()
    {
        foreach (var audition in Directory.GetFiles(photoFolder, "*-audition.jpg"))
        {
            File.Delete(audition);
        }
    }

    /// <summary>Null until the challenge ends, so nobody can peek at a face early.</summary>
    public string? FindAudition(string playerId)
    {
        lock (gate)
        {
            return engine.State.Phase != Phase.Challenge && engine.State.Challenge?.Auditions.ContainsKey(playerId) == true && File.Exists(AuditionPath(playerId))
                ? AuditionPath(playerId)
                : null;
        }
    }

    public string? SaveAudition(string token, byte[] photo) => Change(e =>
    {
        var player = e.State.Players.FirstOrDefault(p => p.Token == token);
        if (player == null)
        {
            return "You're no longer in this game.";
        }
        if (!IsJpeg(photo))
        {
            return "That file isn't a photo.";
        }
        var error = e.SubmitAudition(player);
        if (error == null)
        {
            File.WriteAllBytes(AuditionPath(player.Id), photo);
        }
        return error;
    });

    private static bool IsJpeg(byte[] photo) => photo is [0xFF, 0xD8, 0xFF, ..];

    public string? SavePhoto(string token, byte[] photo) => Change(e =>
    {
        var player = e.State.Players.FirstOrDefault(p => p.Token == token);
        if (player == null)
        {
            return "You're no longer in this game.";
        }
        if (e.State.Phase != Phase.Lobby && !player.RetakeRequested)
        {
            return "Photos can only be changed in the lobby.";
        }
        if (!IsJpeg(photo))
        {
            return "That file isn't a photo.";
        }
        File.WriteAllBytes(PhotoPath(player.Id), photo);
        player.PhotoVersion = Math.Max(player.PhotoVersion + 1, (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        player.RetakeRequested = false;
        return null;
    });

    public string? RemovePhoto(string playerId, bool askForRetake) => ChangePlayer(playerId, (_, player) =>
    {
        if (askForRetake)
        {
            player.RetakeRequested = true;
        }
        else
        {
            File.Delete(PhotoPath(playerId));
            player.PhotoVersion = 0;
        }
        return null;
    });

    // ---------- Sending views ----------

    public void Broadcast()
    {
        lock (gate)
        {
            var connectedIds = connections.Values.Where(c => c.PlayerId != null).Select(c => c.PlayerId!).Concat(engine.State.Players.Where(p => p.IsPretend).Select(p => p.Id)).ToHashSet();
            foreach (var (connectionId, connection) in connections.ToList())
            {
                var view = BuildView(connection, connectedIds);
                _ = view == null
                    ? hub.Clients.Client(connectionId).SendAsync("seatLost")
                    : hub.Clients.Client(connectionId).SendAsync("view", view);
            }
        }
    }

    private Dictionary<string, object?>? BuildView(Connection connection, HashSet<string> connectedIds)
    {
        if (awaitingResume && connection.Screen != Screen.Host)
        {
            var waitingView = new Dictionary<string, object?> { ["phase"] = "Resume" };
            if (connection.Screen == Screen.Tv)
            {
                waitingView["joinUrl"] = JoinUrl;
                waitingView["hostPin"] = connection.OnThisMachine && !connections.Values.Any(c => c.Screen == Screen.Host) ? access.Pin : null;
            }
            return waitingView;
        }
        switch (connection.Screen)
        {
            case Screen.Host:
                var hostView = derby != null ? new DerbyViews(derby).ForHost(connectedIds, undo.Count > 0)
                    : museum != null ? new MuseumViews(museum).ForHost(connectedIds, undo.Count > 0)
                    : quiz != null ? new QuizViews(quiz).ForHost(connectedIds, undo.Count > 0)
                    : party != null ? party.ForHost(connectedIds, undo.Count > 0)
                    : WithMenu(views.ForHost(connectedIds, undo.Count > 0));
                hostView["awaitingResume"] = awaitingResume;
                hostView["volume"] = volume;
                hostView["simpleIds"] = engine.State.Players.Where(p => p.IsSimple).Select(p => p.Id);
                hostView["musicOff"] = musicOff;
                return hostView;
            case Screen.Player:
                var player = engine.Find(connection.PlayerId);
                if (player == null)
                {
                    return null;
                }
                var playerView = derby != null ? new DerbyViews(derby).ForPlayer(player) : museum != null ? new MuseumViews(museum).ForPlayer(player) : quiz != null ? new QuizViews(quiz).ForPlayer(player) : party != null ? party.ForPlayer(player) : WithMenu(views.ForPlayer(player));
                playerView["isSimple"] = player.IsSimple;
                return playerView;
            default:
                var tvView = derby != null ? new DerbyViews(derby).Tv() : museum != null ? new MuseumViews(museum).Tv() : quiz != null ? new QuizViews(quiz).Tv() : party != null ? party.Tv() : WithMenu(views.Tv());
                tvView["joinUrl"] = JoinUrl;
                tvView["volume"] = volume;
                tvView["musicOff"] = musicOff;
                tvView["hostPin"] = connection.OnThisMachine && !hostHasConnected ? access.Pin : null;
                return tvView;
        }
    }

    private Dictionary<string, object?> WithMenu(Dictionary<string, object?> view)
    {
        if (engine.State.Phase == Phase.Lobby)
        {
            view["menu"] = Menu;
            view["gameChoice"] = engine.State.GameChoice;
        }
        return view;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(0.5));
        var lastSeen = (engine.State.Phase, engine.State.RevealCount);
        var changedAt = DateTime.UtcNow;
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            bool revealed;
            lock (gate)
            {
                var now = (engine.State.Phase, engine.State.RevealCount);
                if (now != lastSeen)
                {
                    lastSeen = now;
                    changedAt = DateTime.UtcNow;
                }
                revealed = !awaitingResume && DateTime.UtcNow - changedAt >= RevealPause && engine.RevealNext();
                revealed |= !awaitingResume && engine.TickBomb();
                revealed |= !awaitingResume && derby?.Tick() == true;
                revealed |= !awaitingResume && museum?.Tick() == true;
                revealed |= !awaitingResume && quiz?.Tick() == true;
                revealed |= !awaitingResume && party?.Tick() == true;
                revealed |= !awaitingResume && pretend.Act(engine, museum, quiz, party);
                if (revealed)
                {
                    SaveSession();
                }
            }
            if (revealed)
            {
                Broadcast();
            }
        }
    }

    // ---------- Files ----------

    private void SaveSession()
    {
        Save("session.json", engine.State);
        Save("derby.json", derby?.State);
        Save("museum.json", museum?.State);
        Save("quiz.json", quiz?.State);
        Save("party.json", party == null ? null : new SavedParty(party.Id, party.Save()));
        Save("undo.json", undo);
    }

    private const int SaveAttempts = 5;

    /// <summary>Writes to a temporary file first so a power cut can't leave a half-written save.</summary>
    private void Save<T>(string file, T value)
    {
        var path = Path.Combine(dataFolder, file);
        var contents = JsonSerializer.Serialize(value, Json);
        for (var attempt = 1; attempt <= SaveAttempts; attempt++)
        {
            try
            {
                File.WriteAllText(path + ".tmp", contents);
                File.Move(path + ".tmp", path, overwrite: true);
                return;
            }
            // On Windows, a virus scanner can hold the file for a moment. Losing a save matters less than losing
            // somebody's tap, and the next change saves everything again.
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (attempt == SaveAttempts)
                {
                    Console.Error.WriteLine($"Couldn't save {file}: {e.Message}");
                    return;
                }
                Thread.Sleep(15 * attempt);
            }
        }
    }

    private T? Load<T>(string file) where T : class
    {
        var path = Path.Combine(dataFolder, file);
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) : null;
        }
        catch (JsonException)
        {
            File.Move(path, path + ".unreadable", overwrite: true);
            return null;
        }
    }
}

public record SavedParty(string Id, string State);

public record HostAccess(string Pin, string Token);

public record GameSettings(string JoinUrl, string DataFolder);
