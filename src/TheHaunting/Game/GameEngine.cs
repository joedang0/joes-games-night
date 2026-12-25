namespace TheHaunting.Game;

/// <summary>All the rules. Player and host actions return null when accepted, or a message to show when refused.</summary>
public partial class GameEngine
{
    public const int MinPlayers = 7;
    public const int MaxPlayers = 10;
    private const int BigGroup = 9;
    private const int LastRound = 6;
    private const double RecruitChance = 0.5;

    private readonly ContentLibrary content;
    private readonly GameHistory history;
    private readonly Random random;
    private readonly Challenges challenges;

    public GameEngine(ContentLibrary content, GameHistory history, Random random)
    {
        this.content = content;
        this.history = history;
        this.random = random;
        challenges = new Challenges(content.Shared, history, random);
    }

    public GameState State { get; set; } = new();
    public ContentLibrary Content => content;
    public Episode Episode => content.Episode(State.EpisodeId!);
    public GameEvent? CurrentEvent => State.CurrentEventId == null ? null : Episode.Events.First(e => e.Id == State.CurrentEventId);
    public IEnumerable<Player> Living => State.Players.Where(p => p.Alive);
    private IEnumerable<Player> LivingMurderers => Living.Where(p => p.Role == Role.Murderer);

    public Player? Find(string? id) => State.Players.FirstOrDefault(p => p.Id == id);

    public Character? CharacterOf(Player player) =>
        State.EpisodeId == null || player.CharacterId == null ? null : Episode.Cast.First(c => c.Id == player.CharacterId);

    /// <summary>The player's own name with their title in front, such as "Captain Joe".</summary>
    public string FullName(Player player) => CharacterOf(player) is { } character ? $"{character.Title} {player.Name}" : player.Name;

    // ---------- Lobby ----------

    private string? ProblemWithName(string name, Player? owner) =>
        name.Length is 0 or > 14 ? "Enter a name of up to 14 characters."
        : State.Players.Any(p => p != owner && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ? "Somebody already has that name."
        : null;

    public string? Rename(Player player, string name)
    {
        name = name.Trim();
        if (State.Phase != Phase.Lobby)
        {
            return "Names can only be changed in the lobby.";
        }
        var problem = ProblemWithName(name, player);
        if (problem == null)
        {
            player.Name = name;
        }
        return problem;
    }

    public (Player? Player, string? Error) Join(string name)
    {
        name = name.Trim();
        if (State.Phase != Phase.Lobby)
        {
            return (null, State.IsTutorial
                ? "They're having a practice round. You can join when it ends."
                : "The game has already started. Ask the host for a seat code if you were already playing.");
        }
        if (State.Players.Count >= MaxPlayers)
        {
            return (null, "The game is full.");
        }
        if (ProblemWithName(name, null) is { } problem)
        {
            return (null, problem);
        }
        var player = new Player { Name = name };
        State.Players.Add(player);
        return (player, null);
    }

    public void RemovePlayer(string id)
    {
        var player = Find(id);
        if (player == null)
        {
            return;
        }
        if (State.Phase == Phase.Lobby)
        {
            State.Players.Remove(player);
            State.MurdererChoiceIds.Remove(id);
            return;
        }
        if (!player.Alive)
        {
            return;
        }
        player.Alive = false;
        player.Fate = Fate.Left;
        if (State.VictimId == id && State.Phase is Phase.Ghosts or Phase.Messages)
        {
            State.VictimId = null;
        }
        if (State.Challenge is { } challenge && challenge.OperatorId == id && Living.Any())
        {
            challenge.OperatorId = Pick(Living).Id;
        }
        if (State.Call is { Finished: false } call && call.PlayerId == id)
        {
            State.Call = null;
        }
        if (State.Phase == Phase.HotSeat && State.LieTest!.PlayerId == id)
        {
            ContinueLieDetector();
        }
        foreach (var other in State.Players)
        {
            other.VoteId = other.VoteId == id ? null : other.VoteId;
            other.Night = other.Night?.TargetId == id ? null : other.Night;
            other.Message = other.Message?.TargetId == id ? null : other.Message;
        }
        State.TiedIds.Remove(id);
    }

    // ---------- Host pacing ----------

    public string? Next()
    {
        switch (State.Phase)
        {
            case Phase.Lobby:
                if (State.Players.Count is < MinPlayers or > MaxPlayers)
                {
                    return $"You need {MinPlayers} to {MaxPlayers} players to start.";
                }
                StartGame();
                break;
            case Phase.Opening when State.IsTutorial: Enter(Phase.Roles, null); break;
            case Phase.Roles when State.IsTutorial: BeginTutorialChallenge(); break;
            case Phase.Morning when State.IsTutorial: EndTutorial(); break;
            case Phase.Roles: BeginOpening(); break;
            case Phase.Opening: BeginDay(); break;
            case Phase.Sharing: BeginSharingResult(); break;
            case Phase.SharingResult: ContinueSharing(); break;
            case Phase.Challenge when Challenges.NeedsStart(State.Challenge!): StartChallengeClock(); break;
            case Phase.Challenge: BeginChallengeResult(); break;
            case Phase.ChallengeResult: BeginDebate(); break;
            case Phase.Debate when State.IsFinale: BeginChoice(); break;
            case Phase.Debate: BeginVote([]); break;
            case Phase.HotSeat: ContinueLieDetector(); break;
            case Phase.Vote: BeginVoteReveal(); break;
            case Phase.VoteReveal: ContinueVoteReveal(); break;
            case Phase.Banished: AfterBanishment(); break;
            case Phase.Advert: BeginAdvertVote(); break;
            case Phase.AdvertVote: BeginAdvertResult(); break;
            case Phase.AdvertResult: BeginNight(); break;
            case Phase.Night: BeginGhosts(); break;
            case Phase.Ghosts: BeginMessages(); break;
            case Phase.Messages: BeginMorning(); break;
            case Phase.Morning when ShowMustEnd: RollCredits(); break;
            case Phase.Morning when FinaleIsDue: BeginFinale(); break;
            case Phase.Morning when LastNightsFootage != null: BeginFootage(); break;
            case Phase.Morning: BeginDay(); break;
            case Phase.Footage when ShowMustEnd: RollCredits(); break;
            case Phase.Footage when FinaleIsDue: BeginFinale(); break;
            case Phase.Footage: BeginDay(); break;
            case Phase.FinaleIntro: BeginDebate(); break;
            case Phase.Choice: BeginChoiceReveal(); break;
            case Phase.ChoiceReveal: ContinueChoiceReveal(); break;
            case Phase.Credits: BeginAwards(); break;
            case Phase.TutorialEnd: return "The practice round is over. Return to the lobby to play.";
            case Phase.Awards: return "The game is over. Return to the lobby for another.";
        }
        return null;
    }

    private void Enter(Phase phase, int? seconds, params string[] script)
    {
        State.Phase = phase;
        State.Script = (TutorialStep?.Script ?? script.ToList()).Select(Say).ToList();
        State.PausedSeconds = null;
        State.TimerEndsAt = seconds == null ? null : DateTime.UtcNow.AddSeconds(seconds.Value);
    }

    public double? SecondsLeft => State.PausedSeconds
        ?? (State.TimerEndsAt == null ? null : Math.Max(0, (State.TimerEndsAt.Value - DateTime.UtcNow).TotalSeconds));

    public void TogglePause()
    {
        if (State.PausedSeconds != null)
        {
            State.TimerEndsAt = DateTime.UtcNow.AddSeconds(State.PausedSeconds.Value);
            State.PausedSeconds = null;
        }
        else if (State.TimerEndsAt != null)
        {
            State.PausedSeconds = SecondsLeft;
        }
    }

    public void AddTime(int seconds)
    {
        if (State.PausedSeconds != null)
        {
            State.PausedSeconds += seconds;
        }
        else if (State.TimerEndsAt != null)
        {
            State.TimerEndsAt = DateTime.UtcNow.AddSeconds(SecondsLeft!.Value + seconds);
        }
    }

    /// <summary>Returns everyone to the lobby with their names and photos.</summary>
    public void NewGame()
    {
        if (!State.IsTutorial)
        {
            history.Record(State);
        }
        State = new GameState
        {
            GameChoice = State.IsTutorial ? State.GameChoice : null,
            EpisodeChoice = State.IsTutorial ? State.EpisodeChoice : null,
            MurdererChoiceIds = State.IsTutorial ? State.MurdererChoiceIds : [],
            MurdererCountChoice = State.IsTutorial ? State.MurdererCountChoice : null,
            Players = State.Players.Where(p => p.Fate != Fate.Left && !p.IsPretend).Select(p => new Player
            {
                Id = p.Id,
                Token = p.Token,
                Name = p.Name,
                PhotoVersion = p.PhotoVersion,
                IsSimple = p.IsSimple
            }).ToList()
        };
    }

    // ---------- Setup ----------

    private void StartGame()
    {
        var used = State.Used = [];
        if (State.EpisodeChoice != null)
        {
            State.EpisodeId = State.EpisodeChoice;
            used.Add("episode:" + State.EpisodeId);
        }
        else
        {
            State.EpisodeId = history.Pick(content.Episodes, e => "episode:" + e.Id, used, random).Id;
        }

        var chosen = State.Players.Where(p => State.MurdererChoiceIds.Contains(p.Id)).ToList();
        DealRoles(chosen.Count > 0 ? chosen.Count : State.MurdererCountChoice ?? RollMurdererCount(State.Players.Count), chosen);
        State.MurdererChoiceIds = [];
        State.MurdererCountChoice = null;
        State.EventIds = Enumerable.Range(0, 3)
            .Select(_ => history.Pick(Episode.Events, e => EpisodeKey("event", e.Id), used, random).Id)
            .ToList();
        Enter(Phase.Roles, null,
            "Everyone, look at your phone and find out who you really are. Show nobody, and keep your face under control.",
            "When every phone is ready, we begin.");
    }

    public const int MostMurderers = 3;

    /// <summary>Only the tablet ever shows this. It's used up by the next real game.</summary>
    public string? ChooseMurderers(List<string> playerIds, int? count)
    {
        if (State.Phase != Phase.Lobby)
        {
            return "The roles have already been dealt.";
        }
        if (playerIds.Count > MostMurderers || count is < 1 or > MostMurderers)
        {
            return $"You can have up to {MostMurderers} murderers.";
        }
        State.MurdererChoiceIds = playerIds.Where(id => Find(id) != null).Distinct().ToList();
        State.MurdererCountChoice = State.MurdererChoiceIds.Count > 0 ? null : count;
        return null;
    }

    private void DealRoles(int murderers, IReadOnlyCollection<Player>? chosen = null)
    {
        var count = State.Players.Count;
        var roles = Enumerable.Repeat(Role.Murderer, murderers).Append(Role.Guard).Append(Role.Watcher).ToList();
        roles.AddRange(Enumerable.Repeat(Role.Contestant, count - roles.Count));
        var shuffledRoles = Shuffle(roles);
        foreach (var player in chosen ?? [])
        {
            // Swaps a murderer's card into their place, leaving everybody else's to chance.
            var from = Enumerable.Range(0, count).First(i => shuffledRoles[i] == Role.Murderer && !chosen!.Contains(State.Players[i]) || State.Players[i] == player && shuffledRoles[i] == Role.Murderer);
            var to = State.Players.IndexOf(player);
            (shuffledRoles[from], shuffledRoles[to]) = (shuffledRoles[to], shuffledRoles[from]);
        }
        var cast = Shuffle(Episode.Cast);
        for (var i = 0; i < count; i++)
        {
            State.Players[i].Role = shuffledRoles[i];
            State.Players[i].CharacterId = cast[i].Id;
        }
    }

    /// <summary>One to three, never announced. Three is rarer in a small group, which could not survive it often.</summary>
    private int RollMurdererCount(int players)
    {
        var (one, two) = players >= BigGroup ? (0.35, 0.5) : (0.5, 0.45);
        var roll = random.NextDouble();
        return roll < one ? 1 : roll < one + two ? 2 : 3;
    }

    private void BeginOpening()
    {
        State.Round = 1;
        var script = history.Pick(Episode.Openings, o => EpisodeKey("opening", o[0]), State.Used, random).ToList();
        if (history.LastWinner != null && content.Shared.LastWinner.TryGetValue(history.LastWinner, out var lines))
        {
            script.Add(history.Pick(lines, l => "lastWinner:" + l, State.Used, random).Replace("{names}", JoinNames(history.LastWinnerNames)));
        }
        script.Add("There may be one murderer. There may be three. Nobody will tell you, and if you catch the last one, {caller} may recruit somebody new.");
        BeginTwist(script);
        Enter(Phase.Opening, null, script.ToArray());
    }

    // ---------- Challenge ----------

    private void BeginChallenge()
    {
        State.Challenge = challenges.Create(Living.ToList(), State.Used);
        Enter(Phase.Challenge, Challenges.Seconds(State.Challenge.Kind),
            Challenges.Rules(State.Challenge.Kind).Prepend($"It's time to play {Challenges.Title(State.Challenge.Kind)}.").ToArray());
    }

    private void StartChallengeClock()
    {
        var seconds = challenges.Start(State.Challenge!, Living.ToList());
        State.TimerEndsAt = seconds == null ? null : DateTime.UtcNow.AddSeconds(seconds.Value);
    }

    public bool BombIsLive => State.Phase == Phase.Challenge
        && State.Challenge is { Kind: ChallengeKind.PassTheBomb, StartedAt: not null, BombIsFinished: false };

    /// <summary>Called about twice a second. Returns true when the screens need updating.</summary>
    public bool TickBomb() =>
        BombIsLive && challenges.TickBomb(State.Challenge!, Living.ToList(), SecondsLeft ?? 0, State.PausedSeconds != null);

    /// <summary>Where the host has got to, so that a double tap can't skip anything.</summary>
    public string Step => $"{State.Phase}:{State.Round}" + (State is { Phase: Phase.Challenge, Challenge.StartedAt: not null }
        ? State.Challenge.BombIsFinished ? ":finished" : ":started"
        : State is { Phase: Phase.SharingResult, NamedShareId: not null } ? ":named" : "");

    public string? SubmitAudition(Player player) =>
        State.Phase != Phase.Challenge || !player.Alive
            ? "The challenge is over."
            : Challenges.SubmitAudition(State.Challenge!, player);

    public string? SubmitAnswers(Player player, List<string> answers) =>
        State.Phase != Phase.Challenge || !player.Alive
            ? "The challenge is over."
            : BombIsLive && State.PausedSeconds != null
            ? "The host has paused the game."
            : challenges.SubmitAnswers(State.Challenge!, player, answers, Living.ToList());

    public string? SubmitDrawing(Player player, List<List<int>> strokes) =>
        State.Phase != Phase.Challenge || !player.Alive
            ? "The challenge is over."
            : challenges.SubmitDrawing(State.Challenge!, player, strokes);

    private void BeginChallengeResult()
    {
        var challenge = State.Challenge!;
        challenge.Won = State.IsTutorial ? true : Challenges.Score(challenge, Living.ToList());
        if (challenge.Won == null)
        {
            Enter(Phase.ChallengeResult, null,
                challenge.Kind == ChallengeKind.CastingCall
                    ? "Cameras down. Let's meet our actors, and look very carefully for anyone who's playing a different part."
                    : "Pencils down. Let's admire the gallery, and look very carefully for anyone who drew something else.",
                "Remember, at least one innocent person was sent the wrong thing too.");
            return;
        }
        if (challenge.Won == false)
        {
            Enter(Phase.ChallengeResult, null,
                "Oh dear. That's a fail, and no clue for anyone.",
                "Were you unlucky, or did somebody want that to go wrong?");
            return;
        }
        var clues = CurrentEvent?.Effect == "doubleClue" ? 2 : 1;
        var script = new List<string> { "You did it! {Voice} must keep a promise, and what you hear next is always true." };
        for (var i = 0; i < clues; i++)
        {
            var clue = TrueClue();
            State.Clues.Add(new Clue(State.Round, clue, Proven: true, null, Honest: true));
            script.Add(clue);
        }
        Enter(Phase.ChallengeResult, null, script.ToArray());
    }

    /// <summary>Always true, and phrased so that it never gives away how many murderers are left.</summary>
    private string TrueClue(Player? listener = null)
    {
        var known = State.Clues.Select(c => c.Text).ToHashSet();
        var candidates = Living.Where(p => p.Id != State.VictimId && p != listener).ToList();
        var innocents = Shuffle(candidates.Where(p => p.Role != Role.Murderer));
        var murderers = Shuffle(candidates.Where(p => p.Role == Role.Murderer));
        if (murderers.Count > 0 && innocents.Count >= 2 && random.Next(3) > 0)
        {
            // Naming two when there are three murderers gives the group a better chance without revealing the number.
            var guilty = murderers.Take(murderers.Count >= 3 ? 2 : 1).ToList();
            var trio = Shuffle(innocents.Take(3 - guilty.Count).Concat(guilty)).Select(p => p.Name);
            return $"At least one of these three is a murderer: {JoinNames(trio)}.";
        }
        var cleared = innocents.FirstOrDefault(p => !known.Contains(Clears(p))) ?? innocents.FirstOrDefault();
        return cleared == null ? "Nobody left here can be trusted." : Clears(cleared);
    }

    private static string Clears(Player player) => $"{player.Name} is not a murderer.";

    // ---------- Debate and voting ----------

    private void BeginDebate()
    {
        if (State.IsFinale)
        {
            Enter(Phase.Debate, 180, "You have three minutes. Look each other in the eye. Is it over, or is one of you still a murderer?");
            return;
        }
        var (seconds, line) = CurrentEvent?.Effect switch
        {
            "shortDebate" => (120, "Two minutes on the clock. Talk fast."),
            "longDebate" => (420, "Seven whole minutes. Make them count, or at least make them loud."),
            _ when State.IsTutorial => (60, ""),
            _ => (240, "Four minutes on the clock. Who's behaving strangely?")
        };
        var script = new List<string> { line, "When it needs livening up, make somebody's phone ring." };
        if (State.Round >= FirstLieDetectorRound && State.LieTest == null)
        {
            script.Add("The lie detector is plugged in. It works once tonight, so if you all agree on somebody, put them in the hot seat.");
        }
        Enter(Phase.Debate, seconds, script.ToArray());
    }

    private void BeginVote(List<string> tiedIds)
    {
        State.TiedIds = tiedIds;
        State.IsRevote = tiedIds.Count > 0;
        State.BanishedId = null;
        State.TieBreak = null;
        State.RevealOrder = [];
        State.RevealCount = 0;
        foreach (var player in State.Players)
        {
            player.VoteId = null;
        }
        Enter(Phase.Vote, 60, State.IsRevote
            ? $"It's a tie between {JoinNames(tiedIds.Select(id => Find(id)!.Name))}. Vote again, and only for one of them. If you tie again, chance decides."
            : State.IsFinale
                ? "Somebody wants to keep going. Vote now. Ghosts, you vote too, but yours only count if it's a tie."
                : "Time's up. Pick up your phones and vote for the person you want gone.");
    }

    public IEnumerable<Player> VoteOptions(Player voter) => Living.Where(p => p != voter
        && (!State.IsRevote || State.TiedIds.Contains(p.Id))
        && (State.IsFinale || CurrentEvent?.Effect != "immunity" || p.Id != State.EventPlayerId));

    public bool CanVote(Player voter) => voter.Alive || (State.IsFinale && voter.Fate != Fate.Left);

    public string? SubmitVote(Player voter, string targetId)
    {
        if (State.Phase != Phase.Vote || !CanVote(voter))
        {
            return "Voting isn't open.";
        }
        if (VoteOptions(voter).All(p => p.Id != targetId))
        {
            return "You can't vote for that person.";
        }
        voter.VoteId = targetId;
        return null;
    }

    private void BeginVoteReveal()
    {
        State.RevealOrder = Suspense.Order(Shuffle(Living.Where(p => p.VoteId != null)
            .SelectMany(p => Enumerable.Repeat(new CastVote(p.Id, p.VoteId!), p.Id == State.CrownedId ? 2 : 1))));
        State.HoldAt = Suspense.VotesBeforeDecision(State.RevealOrder);
        State.RevealCount = 0;
        State.HideVoters = !State.IsFinale && CurrentEvent?.Effect == "secretBallot";
        Enter(Phase.VoteReveal, null,
            "The votes are in. Lights down, please.",
            "The TV reveals them one at a time, then stops before the vote that settles it. Leave a horrible pause, then press the button.");
    }

    /// <summary>Shows the next vote or choice. Returns false when it's the host's turn to press the button.</summary>
    public bool RevealNext()
    {
        if (State.Phase is not (Phase.VoteReveal or Phase.ChoiceReveal) || State.RevealCount >= State.HoldAt)
        {
            return false;
        }
        State.RevealCount++;
        return true;
    }

    private void ContinueVoteReveal()
    {
        if (State.RevealCount < State.HoldAt)
        {
            State.RevealCount = State.HoldAt;
        }
        else if (State.RevealCount < State.RevealOrder.Count)
        {
            State.RevealCount = State.RevealOrder.Count;
            State.HoldAt = State.RevealCount;
        }
        else
        {
            CountVotes();
        }
    }

    private void CountVotes()
    {
        State.Ballots.AddRange(State.RevealOrder.Distinct().Select(v => new Ballot(State.Round, v.VoterId, v.TargetId, State.IsRevote)));
        var totals = State.RevealOrder.Where(v => Find(v.TargetId)!.Alive).GroupBy(v => v.TargetId).ToList();
        if (totals.Count == 0)
        {
            Enter(Phase.Banished, null, "Nobody voted. How very polite. Nobody leaves today.");
            return;
        }
        var top = totals.Where(g => g.Count() == totals.Max(x => x.Count())).Select(g => g.Key).ToList();
        if (top.Count > 1 && !State.IsFinale && !State.IsRevote)
        {
            BeginVote(top);
            return;
        }
        var script = new List<string>();
        if (top.Count > 1)
        {
            top = BreakTie(top, script);
        }
        Banish(Find(top[0])!, script);
    }

    /// <summary>In the finale the ghosts decide. Otherwise, or if they tie too, it's chance.</summary>
    private List<string> BreakTie(List<string> tied, List<string> script)
    {
        var ghostVotes = State.Players
            .Where(p => !p.Alive && p.VoteId != null && tied.Contains(p.VoteId))
            .GroupBy(p => p.VoteId!)
            .ToList();
        if (State.IsFinale && ghostVotes.Count > 0)
        {
            var favourites = ghostVotes.Where(g => g.Count() == ghostVotes.Max(x => x.Count())).Select(g => g.Key).ToList();
            if (favourites.Count == 1)
            {
                State.TieBreak = "The ghosts broke the tie.";
                script.Add("It's a tie, so we ask the dead. They do have opinions.");
                return favourites;
            }
            tied = favourites;
        }
        State.TieBreak = "Still a tie, so chance decided.";
        script.Add("Still a tie. We spin the wheel. The wheel does not care about your feelings.");
        return [Pick(tied)];
    }

    private void Banish(Player player, List<string> script)
    {
        State.BanishedId = player.Id;
        player.Alive = false;
        player.Fate = Fate.Banished;
        player.RoleIsPublic = !State.IsFinale;
        script.Add($"{player.Name}, you are banished.");
        var lines = State.IsFinale ? Episode.BanishedFinale
            : player.Role == Role.Murderer ? Episode.BanishedMurderer
            : Episode.BanishedInnocent;
        script.Add(Fill(history.Pick(lines, l => EpisodeKey("banished", l), State.Used, random), player));
        if (!State.IsFinale)
        {
            script.Add($"{player.Name} was {RoleName(player.Role)}.");
        }
        Enter(Phase.Banished, null, script.ToArray());
    }

    private void AfterBanishment()
    {
        if (State.IsTutorial)
        {
            BeginNight();
        }
        else if (ShowMustEnd)
        {
            RollCredits();
        }
        else if (State.IsFinale)
        {
            BeginDebate();
        }
        else if (FinaleIsDue)
        {
            BeginFinale();
        }
        else if (AdvertIsDue)
        {
            BeginAdvert();
        }
        else
        {
            BeginNight();
        }
    }

    // ---------- Night ----------

    private void BeginNight()
    {
        SettleCall();
        State.Round++;
        State.TwistNews = null;
        State.CrownedId = null;
        State.VictimId = null;
        State.DeathText = null;
        MaybeRecruit();
        State.DecoyId = PickOrNull(Living.Where(p => p.Role is Role.Contestant or Role.Watcher))?.Id;
        foreach (var player in State.Players)
        {
            player.Night = null;
        }
        Enter(Phase.Night, 60,
            history.Pick(Episode.Nights, l => EpisodeKey("night", l), State.Used, random),
            "Everyone still alive, use your phone. Nobody comments, nobody peeks.");
    }

    /// <summary>Catching the last murderer early doesn't always end it, so the group can never be sure.</summary>
    private void MaybeRecruit()
    {
        if (State.IsTutorial || LivingMurderers.Any() || State.NewMurdererRecruited || random.NextDouble() >= RecruitChance)
        {
            return;
        }
        var next = PickOrNull(Living.Where(p => p.Role == Role.Contestant)) ?? Pick(Living);
        next.Role = Role.Murderer;
        State.NewMurdererRecruited = true;
        AddNote(next, "{caller} has made you an offer you can't refuse. You are now a murderer, and you work alone.");
    }

    public IEnumerable<Player> NightTargets(Player player) => player.Role switch
    {
        Role.Murderer => Living.Where(p => p.Role != Role.Murderer && !WonTonightsAdvert(p)),
        Role.Guard => Living.Where(p => p.Id != player.LastProtectedId),
        _ => Living.Where(p => p != player)
    };

    public string? SubmitNight(Player player, NightChoice choice)
    {
        if (State.Phase != Phase.Night || !player.Alive)
        {
            return "It isn't night.";
        }
        if (choice.TargetId != null && NightTargets(player).All(p => p.Id != choice.TargetId))
        {
            return "You can't pick that person.";
        }
        player.Night = choice;
        return null;
    }

    private void ResolveNight()
    {
        var guard = Living.FirstOrDefault(p => p.Role == Role.Guard);
        if (guard != null)
        {
            guard.LastProtectedId = guard.Night?.TargetId;
        }
        var picks = LivingMurderers.Where(p => p.Night != null).GroupBy(p => p.Night!.TargetId).ToList();
        if (picks.Count > 0)
        {
            var target = Pick(picks.Where(g => g.Count() == picks.Max(x => x.Count()))).Key;
            State.VictimId = target == guard?.Night?.TargetId || target == State.CallerProtectsId || Challenges.IsHidingTonight(State.Challenge, target) ? null : target;
        }
        if (State.IsTutorial)
        {
            EnsureTutorialVictim(guard);
        }
        State.GossipPlayerId = Shuffle(Living.Where(p => p.Role == Role.Contestant && p.Night?.TargetId != null))
            .GroupBy(p => p.Night!.TargetId).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key;
    }

    // ---------- Ghosts ----------

    private void BeginGhosts()
    {
        ResolveNight();
        foreach (var player in State.Players)
        {
            player.LastWords = null;
        }
        foreach (var ghost in State.Players.Where(p => !p.Alive))
        {
            ghost.Message = null;
            ghost.Fragment = ghost.Role != Role.Murderer ? TrueClue()
                : LivingMurderers.Any() ? $"You know the truth: {JoinNames(LivingMurderers.Select(p => p.Name))}. Mislead everyone."
                : "None of your kind are left. Cause trouble anyway.";
        }
        Enter(Phase.Ghosts, 60,
            history.Pick(Episode.Ghosts, l => EpisodeKey("ghosts", l), State.Used, random),
            "Ghosts, send your message.",
            "Everyone still alive, draw your last words, in case you don't wake up. A picture only, with no letters or numbers. We'll only see it if you're dead.");
    }

    public string? SubmitMessage(Player ghost, GhostMessage message)
    {
        if (State.Phase != Phase.Ghosts || ghost.Alive)
        {
            return "Nobody is listening.";
        }
        if (Find(message.TargetId) is not { Alive: true })
        {
            return "Pick somebody living.";
        }
        ghost.Message = message;
        return null;
    }

    public string? SubmitLastWords(Player player, List<List<int>> strokes)
    {
        if (State.Phase != Phase.Ghosts || !player.Alive)
        {
            return "It's too late for last words.";
        }
        if (!Challenges.IsValidDrawing(strokes))
        {
            return Challenges.InvalidDrawing;
        }
        player.LastWords = strokes;
        return null;
    }

    private void BeginMessages()
    {
        var messages = State.Players
            .Where(p => !p.Alive && p.Message != null)
            .Select(p => (p.Message!.TargetId, p.Message.Trust, Author: (string?)p.Id, Honest: p.Role != Role.Murderer))
            .ToList();

        // One extra message of unknown honesty means a lone ghost's message can't be told apart.
        var subject = Pick(Living.Where(p => p.Id != State.VictimId));
        var honest = CurrentEvent?.Effect == "honestStation" || random.Next(2) == 0;
        if (Find(State.CallerSmearsId) is { Alive: true } smeared)
        {
            messages.Add((smeared.Id, false, null, smeared.Role == Role.Murderer));
        }
        else
        {
            messages.Add((subject.Id, honest == (subject.Role != Role.Murderer), null, honest));
        }

        foreach (var message in Shuffle(messages))
        {
            var name = Find(message.TargetId)!.Name;
            State.Clues.Add(new Clue(State.Round, message.Trust ? $"Trust {name}." : $"Don't trust {name}.", false, message.Author, message.Honest));
        }
        Enter(Phase.Messages, null,
            "The dead have something to say. Read each message out loud.",
            "One of them came from {voice}. Any of them could be a lie.");
    }

    // ---------- Morning ----------

    private void BeginMorning()
    {
        var script = new List<string>();
        if (Find(State.VictimId) is { Alive: true } victim)
        {
            State.QuietNights = 0;
            State.DeathText = Fill(State.IsTutorial
                ? content.Shared.Tutorial.Death
                : history.Pick(Episode.Deaths, d => EpisodeKey("death", d), State.Used, random), victim);
            victim.Alive = false;
            victim.Fate = Fate.Murdered;
            script.Add(State.DeathText);
            script.Add($"{victim.Name} is dead, and was not a murderer.");
            if (victim.LastWords != null)
            {
                script.Add($"{victim.Name} left us one last picture. What were they trying to say?");
            }
            SearchCabin(victim, script);
        }
        else
        {
            State.VictimId = null;
            State.QuietNights++;
            State.DeathText = history.Pick(Episode.Survivals, s => EpisodeKey("survival", s), State.Used, random);
            script.Add(State.DeathText);
            script.Add("Were they protected? Was it mercy? Or have you already caught them all?");
        }

        State.CurrentEventId = null;
        State.EventPlayerId = null;
        if (!State.IsTutorial && !ShowMustEnd && !FinaleIsDue)
        {
            RunEvent(script);
            if (Twist?.Id == Crown)
            {
                PassTheCrown(script);
            }
            RecordFootage();
        }
        foreach (var watcher in State.Players.Where(p => p.Role == Role.Watcher && p.Night?.TargetId != null))
        {
            var watched = Find(watcher.Night!.TargetId)!;
            AddNote(watcher, $"{watched.Name} {(LeftTheirRoom(watched) ? "left" : "did not leave")} their {{room}} last night.");
        }
        Enter(Phase.Morning, null, script.ToArray());
    }

    private void RunEvent(List<string> script)
    {
        if (State.Round - 2 >= State.EventIds.Count)
        {
            return;
        }
        State.CurrentEventId = State.EventIds[State.Round - 2];
        var current = CurrentEvent!;
        if (current.Effect is "immunity" or "silence")
        {
            State.EventPlayerId = Pick(Living).Id;
        }
        else if (current.Effect == "letter")
        {
            var innocent = Pick(Living.Where(p => p.Role != Role.Murderer));
            var reader = Pick(Living.Where(p => p != innocent));
            AddNote(reader, $"The letter says: \"{Clears(innocent)}\"");
        }
        script.Add(NameEventPlayer(current.Text));
        script.Add(NameEventPlayer(current.Rule));
    }

    public string NameEventPlayer(string text) => text.Replace("{name}", Find(State.EventPlayerId)?.Name);

    // ---------- Finale ----------

    private int Finalists => State.Players.Count >= BigGroup ? 4 : 3;

    public bool FinaleIsDue => Living.Count() <= Finalists || State.QuietNights >= 2 || State.Round >= LastRound;

    /// <summary>Two people can't usefully vote, and nothing is left to decide once everybody is a murderer.</summary>
    public bool ShowMustEnd => Living.Count() <= 2 || Living.All(p => p.Role == Role.Murderer);

    private void BeginFinale()
    {
        State.IsFinale = true;
        State.TwistNews = null;
        State.CrownedId = null;
        State.CurrentEventId = null;
        State.EventPlayerId = null;
        var script = history.Pick(Episode.Finales, f => EpisodeKey("finale", f[0]), State.Used, random).ToList();
        script.Add("Each of you will secretly choose to end {show}, or keep going. If everyone chooses to end it, it ends. If even one person wants to keep going, somebody else must be banished.");
        script.Add("From now on, nobody's role is revealed. If a murderer is still here when {show} ends, they win.");
        Enter(Phase.FinaleIntro, null, script.ToArray());
    }

    private void BeginChoice()
    {
        State.Choices = [];
        State.RevealCount = 0;
        foreach (var player in State.Players)
        {
            player.WantsToEnd = null;
        }
        Enter(Phase.Choice, 45, "Pick up your phones. End {show}, or keep going? Choose in secret.");
    }

    public string? SubmitChoice(Player player, bool end)
    {
        if (State.Phase != Phase.Choice || !player.Alive)
        {
            return "There's nothing to choose right now.";
        }
        player.WantsToEnd = end;
        return null;
    }

    private void BeginChoiceReveal()
    {
        State.Choices = Shuffle(Living)
            .Select(p => new FinalChoice(p.Id, p.WantsToEnd ?? false))
            .OrderByDescending(c => c.End)
            .ToList();
        State.HoldAt = State.Choices.Count - 1;
        State.RevealCount = 0;
        Enter(Phase.ChoiceReveal, null,
            "Your choices are locked. One light at a time.",
            "The TV stops before the last one. Make them wait, then press the button.");
    }

    private void ContinueChoiceReveal()
    {
        if (State.RevealCount < State.HoldAt)
        {
            State.RevealCount = State.HoldAt;
        }
        else if (State.RevealCount < State.Choices.Count)
        {
            State.RevealCount = State.Choices.Count;
            State.HoldAt = State.RevealCount;
        }
        else if (State.Choices.All(c => c.End))
        {
            RollCredits();
        }
        else
        {
            BeginVote([]);
        }
    }

    public bool CanEndShow => !State.IsTutorial && State.Phase is not (Phase.Lobby or Phase.Roles or Phase.Credits or Phase.Awards);

    /// <summary>The host's last word, for when it's late or nobody can agree to stop.</summary>
    public string? EndShow()
    {
        if (!CanEndShow)
        {
            return "There's no show to end right now.";
        }
        RollCredits();
        return null;
    }

    private void RollCredits()
    {
        var survivors = LivingMurderers.Count();
        State.Winner = survivors > 0 ? Role.Murderer : Role.Contestant;
        var murdererCount = State.Players.Count(p => p.Role == Role.Murderer);
        var murdered = State.Players.Count(p => p.Fate == Fate.Murdered);
        var ending = survivors == 0
            ? murdered <= 1 ? "contestantsEasy" : "contestants"
            : survivors == murdererCount ? "murderersFlawless" : "murderers";
        State.EndingText = history.Pick(Episode.Endings[ending], l => EpisodeKey("ending", l), State.Used, random)
            .Replace("{murderers}", JoinNames(State.Players.Where(p => p.Role == Role.Murderer).Select(p => p.Name)));
        foreach (var player in State.Players)
        {
            player.RoleIsPublic = true;
        }
        history.Record(State);
        Enter(Phase.Credits, null, State.EndingText);
    }

    // ---------- Helpers ----------

    public string RoleName(Role role) => role switch
    {
        Role.Murderer => "a murderer",
        Role.Guard => Say("{guard}"),
        Role.Watcher => Say("{watcher}"),
        _ => Say("an innocent {member}")
    };

    private void AddNote(Player player, string text) => player.Notes.Add(new Note(State.Round, Say(text)));

    /// <summary>Swaps "{caller}" and the like for this story's own words.</summary>
    public string Say(string text)
    {
        foreach (var (key, word) in State.EpisodeId == null ? [] : Episode.Words)
        {
            text = text.Replace($"{{{key}}}", word).Replace($"{{{Capitalise(key)}}}", Capitalise(word));
        }
        return text;
    }

    private static string Capitalise(string word) => char.ToUpperInvariant(word[0]) + word[1..];

    private string EpisodeKey(string kind, string value) => $"{State.EpisodeId}:{kind}:{value}";

    private string Fill(string text, Player player) => text.Replace("{name}", player.Name).Replace("{full}", FullName(player));

    public static string JoinNames(IEnumerable<string> names)
    {
        var list = names.ToList();
        return list.Count < 2 ? string.Concat(list) : string.Join(", ", list.Take(list.Count - 1)) + " and " + list[^1];
    }

    private T Pick<T>(IEnumerable<T> items)
    {
        var list = items.ToList();
        return list[random.Next(list.Count)];
    }

    private T? PickOrNull<T>(IEnumerable<T> items) where T : class
    {
        var list = items.ToList();
        return list.Count == 0 ? null : Pick(list);
    }

    private List<T> Shuffle<T>(IEnumerable<T> items)
    {
        var array = items.ToArray();
        random.Shuffle(array);
        return array.ToList();
    }
}
