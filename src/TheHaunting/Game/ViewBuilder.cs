namespace TheHaunting.Game;

/// <summary>Builds what each screen may know. Anything secret must only be added to the host view or to its owner's view.</summary>
public class ViewBuilder(GameEngine engine)
{
    private GameState State => engine.State;

    public Dictionary<string, object?> Tv()
    {
        var view = Public();
        // The pictures are only on the TV, so that phones can't be used to look at them again.
        view["pictures"] = State.Phase == Phase.Challenge && State.Challenge!.Kind == ChallengeKind.Blackout
            ? new { State.Challenge.Before, State.Challenge.After }
            : null;
        view["bombReached"] = engine.BombIsLive ? engine.Living.Count(p => Challenges.HasHeld(State.Challenge!, p)) : null;
        return view;
    }

    public Dictionary<string, object?> ForPlayer(Player player)
    {
        var view = Public();
        view["you"] = You(player);
        view["prompt"] = Prompt(player);
        view["speech"] = State.EpisodeId == null ? null : engine.Episode.Speech;
        view["fuse"] = engine.BombIsLive && player is { Alive: true, Role: Role.Murderer } ? Timer() : null;
        view["tip"] = engine.TutorialStep is { } step ? engine.Say(player.Alive ? step.Phone : step.Ghost ?? step.Phone) : null;
        return view;
    }

    public Dictionary<string, object?> ForHost(IReadOnlySet<string> connectedIds, bool canGoBack)
    {
        var view = Public();
        view["script"] = State.Script;
        view["step"] = engine.Step;
        view["timer"] = State.Challenge?.BombIsFinished == true && State.Phase == Phase.Challenge ? null : Timer();
        view["nextLabel"] = NextLabel();
        view["canGoBack"] = canGoBack;
        view["episodes"] = engine.Content.Episodes.Select(e => new { e.Id, e.Title, e.Tagline, Twist = e.Twist?.Rule });
        view["minTutorialPlayers"] = GameEngine.MinTutorialPlayers;
        view["episodeChoice"] = State.EpisodeChoice;
        view["canEndShow"] = engine.CanEndShow;
        view["murdererChoice"] = new { Ids = State.MurdererChoiceIds, Count = State.MurdererCountChoice };
        view["allPlayers"] = State.Players.Select(p => new
        {
            p.Id,
            RoleName = State.Phase == Phase.Lobby ? null : engine.RoleName(p.Role),
            Connected = connectedIds.Contains(p.Id),
            Waiting = IsExpectedToAct(p) && !HasActed(p),
            HasPhoto = p.PhotoVersion > 0,
            p.RetakeRequested
        });
        view["canRingPhone"] = engine.CanRingPhone;
        view["canUseLieDetector"] = engine.CanUseLieDetector;
        view["shares"] = State.Phase is Phase.Sharing or Phase.SharingResult ? State.Shares.Select(s => new { s.Id, s.Text }) : null;
        view["callSecret"] = State.Phase == Phase.Debate && State.Call?.Round == State.Round
            ? new { Name = engine.Find(State.Call.PlayerId)?.Name, State.Call.Kind, State.Call.Text }
            : null;
        view["messageSources"] = State.Clues.Where(c => !c.Proven).Select(c => new
        {
            c.Round,
            c.Text,
            Source = c.AuthorId == null ? engine.Say("{voice}") : engine.Find(c.AuthorId)?.Name,
            c.Honest
        });
        return view;
    }

    private Dictionary<string, object?> Public()
    {
        var morning = State.Phase == Phase.Morning;
        return new Dictionary<string, object?>
        {
            ["phase"] = State.Phase,
            ["round"] = State.Round,
            ["gameId"] = State.GameId,
            ["isFinale"] = State.IsFinale,
            ["minPlayers"] = GameEngine.MinPlayers,
            ["maxPlayers"] = GameEngine.MaxPlayers,
            ["tutorial"] = TutorialView(),
            ["episode"] = State.EpisodeId != null ? new { engine.Episode.Title, engine.Episode.Tagline, engine.Episode.Id } : null,
            ["words"] = State.EpisodeId != null ? engine.Episode.Words : null,
            ["twist"] = engine.Twist == null ? null : new { engine.Twist.Title, engine.Twist.Rule },
            ["twistNews"] = State.TwistNews,
            ["sharing"] = SharingView(),
            // Only the murderers and the host may know when the bomb goes off.
            ["timer"] = State is { Phase: Phase.Challenge, Challenge.Kind: ChallengeKind.PassTheBomb } ? null : Timer(),
            ["players"] = State.Players.Select(Card),
            ["clues"] = State.Clues.Select(c => new { c.Round, c.Text, c.Proven }),
            ["footage"] = State.Phase is Phase.Morning ? State.Footage.Where(f => f.Round < State.Round) : State.Footage,
            ["call"] = State.Phase == Phase.Debate && !State.IsFinale && State.Call?.Round == State.Round
                ? new { State.Call.PlayerId, State.Call.Answered, State.Call.Finished }
                : null,
            ["lieTest"] = LieTestView(),
            ["lieDetectorReady"] = engine.CanUseLieDetector,
            ["advert"] = State.Phase is Phase.Advert or Phase.AdvertVote or Phase.AdvertResult
                ? new { State.Advert!.PlayerIds, State.Advert.Product, State.Advert.WinnerId }
                : null,
            ["awards"] = State.Phase == Phase.Awards ? State.Awards : [],
            ["ready"] = Ready(),
            ["challenge"] = ChallengeView(),
            ["gossip"] = morning ? engine.Find(State.GossipPlayerId)?.Name : null,
            ["death"] = morning ? new { State.VictimId, Text = State.DeathText, engine.Find(State.VictimId)?.LastWords } : null,
            ["event"] = engine.CurrentEvent == null
                ? null
                : new
                {
                    engine.CurrentEvent.Title,
                    Text = engine.NameEventPlayer(engine.CurrentEvent.Text),
                    Rule = engine.NameEventPlayer(engine.CurrentEvent.Rule)
                },
            ["reveal"] = RevealView(),
            ["tiedIds"] = State.Phase == Phase.Vote ? State.TiedIds : [],
            ["banished"] = State.Phase == Phase.Banished ? new { Id = State.BanishedId, State.TieBreak } : null,
            ["ending"] = State.Phase is Phase.Credits or Phase.Awards
                ? new { MurderersWon = State.Winner == Role.Murderer, Text = State.EndingText }
                : null
        };
    }

    private object? Timer() => engine.SecondsLeft == null ? null : new { Seconds = engine.SecondsLeft, Paused = State.PausedSeconds != null };

    private object? TutorialView()
    {
        if (engine.TutorialStep is not { } step)
        {
            return null;
        }
        var tutorial = engine.Content.Shared.Tutorial;
        return new
        {
            Step = tutorial.Steps.IndexOf(step) + 1,
            Total = tutorial.Steps.Count,
            Tv = engine.Say(step.Tv),
            StillToCome = State.Phase == Phase.TutorialEnd ? tutorial.StillToCome.Select(engine.Say) : []
        };
    }

    /// <summary>Nothing is shown until everyone has finished writing, and then only one author is ever named.</summary>
    private object? SharingView() => State.Phase switch
    {
        Phase.Sharing => new { Prompt = State.SharingPrompt },
        Phase.SharingResult => new
        {
            Prompt = State.SharingPrompt,
            Shares = State.Shares.Select(s => new { s.Text, AuthorId = s.Id == State.NamedShareId ? s.PlayerId : null })
        },
        _ => null
    };

    private object Card(Player player) => new
    {
        player.Id,
        player.Name,
        FullName = engine.FullName(player),
        engine.CharacterOf(player)?.Description,
        Photo = player.PhotoVersion > 0 ? $"/photo/{player.Id}?v={player.PhotoVersion}" : null,
        Badge = engine.BadgeOf(player),
        player.Alive,
        player.Fate,
        RevealedRole = player.RoleIsPublic ? engine.RoleName(player.Role) : null,
        RevealedMurderer = player.RoleIsPublic && player.Role == Role.Murderer
    };

    private object? ChallengeView()
    {
        if (State.Challenge is not { } challenge || State.Phase is not (Phase.Challenge or Phase.ChallengeResult or Phase.Debate) || State.IsFinale)
        {
            return null;
        }
        var finished = State.Phase != Phase.Challenge;
        var living = engine.Living.ToList();
        return new
        {
            challenge.Kind,
            Title = Challenges.Title(challenge.Kind),
            Rules = Challenges.Rules(challenge.Kind),
            challenge.Questions,
            challenge.Needed,
            OperatorId = challenge.OperatorId,
            Digits = challenge.Code.Length,
            Won = finished ? challenge.Won : null,
            challenge.StartedAt,
            challenge.BombIsFinished,
            Defused = challenge.BombIsFinished && Challenges.EveryoneHasHeld(challenge, living),
            HolderId = finished || challenge.BombIsFinished ? challenge.HolderId : null,
            Passes = finished ? challenge.Passes : [],
            Living = living.Count,
            Recap = finished ? Challenges.Recap(challenge, living) : null,
            Wires = challenge.Kind == ChallengeKind.CutTheWire ? Challenges.Wires : [],
            SafeWire = finished && challenge.Kind == ChallengeKind.CutTheWire ? challenge.SafeWire : (int?)null,
            CutWire = finished && challenge.Kind == ChallengeKind.CutTheWire ? Challenges.CutWire(challenge) : null,
            WireVotes = finished && challenge.Kind == ChallengeKind.CutTheWire
                ? challenge.Answers.ToDictionary(a => a.Key, a => int.Parse(a.Value[0]))
                : [],
            Taps = finished && challenge.Kind == ChallengeKind.TenSeconds
                ? Challenges.TapTimes(challenge).Select(t => new { t.PlayerId, t.Seconds })
                : [],
            Auditions = finished ? challenge.Auditions.ToDictionary(a => a.Key, a => $"/audition/{a.Key}?v={a.Value}") : [],
            Drawings = finished ? challenge.Drawings : [],
            Entered = finished && challenge.Kind == ChallengeKind.DeadAir ? challenge.Answers.Values.FirstOrDefault()?[0] : null,
            Correct = finished && challenge.Kind == ChallengeKind.Blackout ? Challenges.CorrectAnswers(challenge) : (int?)null,
            ChangedBox = finished && challenge.Kind == ChallengeKind.Blackout ? challenge.ChangedBox + 1 : (int?)null,
            TopAnswers = finished
                ? Challenges.TopAnswers(challenge).Select(t => new { t.Question, t.PlayerIds, t.Votes })
                : []
        };
    }

    /// <summary>Questions and answers are said out loud, but which answers were lies is never shown.</summary>
    private object? LieTestView() => State.LieTest is not { } test ? null : new
    {
        test.PlayerId,
        Questions = test.Questions.Select(q => q.Text),
        test.Answers,
        Lies = test.Revealed ? test.Lies : (int?)null
    };

    private object? RevealView() => State.Phase switch
    {
        Phase.VoteReveal => new
        {
            Total = State.RevealOrder.Count,
            Votes = State.RevealOrder.Take(State.RevealCount).Select(v => new { VoterId = State.HideVoters ? null : v.VoterId, v.TargetId }),
            Holding = State.RevealCount == State.HoldAt && State.RevealCount < State.RevealOrder.Count,
            Finished = State.RevealCount == State.RevealOrder.Count
        },
        Phase.ChoiceReveal => new
        {
            Total = State.Choices.Count,
            Choices = State.Choices.Take(State.RevealCount),
            Holding = State.RevealCount == State.HoldAt && State.RevealCount < State.Choices.Count,
            Finished = State.RevealCount == State.Choices.Count
        },
        _ => null
    };

    private bool IsExpectedToAct(Player player) => State.Phase switch
    {
        Phase.Roles or Phase.Night or Phase.Choice or Phase.Sharing => player.Alive,
        Phase.Vote => engine.CanVote(player),
        Phase.Challenge => Challenges.IsExpected(State.Challenge!, player),
        Phase.Ghosts => player.Fate != Fate.Left,
        Phase.AdvertVote => engine.CanJudgeAdvert(player),
        Phase.HotSeat => State.LieTest!.PlayerId == player.Id && !State.LieTest.Revealed,
        _ => false
    };

    private bool HasActed(Player player) => State.Phase switch
    {
        Phase.Roles => player.Ready,
        Phase.Sharing => State.Shares.Any(s => s.PlayerId == player.Id),
        Phase.Night => player.Night != null,
        Phase.Choice => player.WantsToEnd != null,
        Phase.Vote => player.VoteId != null,
        Phase.Challenge => Challenges.HasAnswered(State.Challenge!, player),
        Phase.Ghosts => player.Alive ? player.LastWords != null : player.Message != null,
        Phase.AdvertVote => player.AdvertVoteId != null,
        Phase.HotSeat => State.LieTest!.Answers.Count > 0,
        _ => false
    };

    private object? Ready()
    {
        var expected = State.Players.Where(IsExpectedToAct).ToList();
        return expected.Count == 0 ? null : new { Done = expected.Count(HasActed), Total = expected.Count };
    }

    private object You(Player player)
    {
        var knowsRole = State.Phase != Phase.Lobby;
        var isMurderer = knowsRole && player.Role == Role.Murderer;
        return new
        {
            player.Id,
            player.Ready,
            player.RetakeRequested,
            RoleName = knowsRole ? engine.RoleName(player.Role) : null,
            RoleHelp = knowsRole ? RoleHelp(player.Role) : null,
            IsMurderer = isMurderer,
            Accomplices = isMurderer
                ? State.Players.Where(p => p != player && p.Role == Role.Murderer).Select(p => p.Name).ToList()
                : [],
            player.Notes
        };
    }

    private object? Prompt(Player player)
    {
        switch (State.Phase)
        {
            case Phase.Challenge when player.Alive:
                var challenge = State.Challenge!;
                return new
                {
                    Private = challenge.Private.GetValueOrDefault(player.Id),
                    HasBomb = engine.BombIsLive && challenge.HolderId == player.Id,
                    IsOperator = challenge.OperatorId == player.Id,
                    Answered = Challenges.HasAnswered(challenge, player),
                    Chosen = challenge.Answers.GetValueOrDefault(player.Id)
                };
            case Phase.Sharing when player.Alive:
                var share = State.Shares.FirstOrDefault(s => s.PlayerId == player.Id);
                return new { Question = State.SharingPrompt, Answered = share != null, Chosen = new { share?.Text } };
            case Phase.Night when player.Alive:
                return new
                {
                    Question = player.Role switch
                    {
                        Role.Murderer => "Who dies tonight?",
                        Role.Guard => "Who will you protect?",
                        Role.Watcher => "Whose door will you watch?",
                        _ => "Who do you suspect most?"
                    },
                    Options = engine.NightTargets(player).Select(p => p.Id),
                    Partners = player.Role == Role.Murderer
                        ? State.Players.Where(p => p != player && p.Alive && p.Role == Role.Murderer && p.Night != null)
                            .Select(p => $"{p.Name} chose {engine.Find(p.Night!.TargetId)?.Name ?? "nobody"}.")
                        : [],
                    Answered = player.Night != null,
                    Chosen = player.Night
                };
            case Phase.Ghosts when !player.Alive:
                return new { player.Fragment, Options = engine.Living.Select(p => p.Id), Answered = player.Message != null, Chosen = player.Message };
            case Phase.Ghosts:
                return new { LastWords = true, Answered = player.LastWords != null };
            case Phase.Debate when !State.IsFinale && State.Call is { Finished: false } call && call.Round == State.Round && call.PlayerId == player.Id:
                return new { call.Answered, Text = call.Answered ? call.Text : null };
            case Phase.HotSeat when State.LieTest!.PlayerId == player.Id && !State.LieTest.Revealed:
                return new { State.LieTest.Questions, Answered = State.LieTest.Answers.Count > 0, Chosen = new { Said = State.LieTest.Answers } };
            case Phase.AdvertVote when engine.CanJudgeAdvert(player):
                return new { Options = State.Advert!.PlayerIds, Answered = player.AdvertVoteId != null, Chosen = new { TargetId = player.AdvertVoteId } };
            case Phase.Vote when engine.CanVote(player):
                return new
                {
                    Options = engine.VoteOptions(player).Select(p => p.Id),
                    Answered = player.VoteId != null,
                    Chosen = new { TargetId = player.VoteId }
                };
            case Phase.Choice when player.Alive:
                return new { Answered = player.WantsToEnd != null, Chosen = new { End = player.WantsToEnd } };
            default:
                return null;
        }
    }

    private string RoleHelp(Role role) => engine.Say(role switch
    {
        Role.Murderer => "Each night, choose who dies, or spare everyone to confuse them. Wreck the challenges without being noticed. You win if any murderer is still here when {show} ends.",
        Role.Guard => "Each night, protect one person from being killed. You can't pick the same person two nights running.",
        Role.Watcher => "Each night, watch one {room} door and learn whether that person left. The murderers do when they kill, and so does {guard}. One innocent person always pops out for snacks.",
        _ => "No special powers, just your wits. Find the murderers and vote them out before {show} ends."
    });

    private string NextLabel() => engine.Say(State.Phase switch
    {
        Phase.Lobby => "Go live",
        Phase.Opening when State.IsTutorial => "Give out the roles",
        Phase.Roles when State.IsTutorial => "Try a challenge",
        Phase.Banished when State.IsTutorial => "Nightfall",
        Phase.Morning when State.IsTutorial => "Finish the practice",
        Phase.Roles => "Tell the story",
        Phase.Opening => "Start the challenge",
        Phase.Sharing => "Read them out",
        Phase.SharingResult => State.NamedShareId == null && State.Shares.Count > 0 ? "Name one of them" : "Start the challenge",
        Phase.Challenge when Challenges.NeedsStart(State.Challenge!) =>
            State.Challenge!.Kind == ChallengeKind.PassTheBomb ? "Light the fuse" : "Start the clock",
        Phase.Challenge when State.Challenge!.BombIsFinished => "Show who passed it",
        Phase.Challenge => "End the challenge",
        Phase.ChallengeResult or Phase.FinaleIntro => "Start the debate",
        Phase.Debate => State.IsFinale ? "End it or keep going?" : "Open the vote",
        Phase.Vote => "Close the vote",
        Phase.VoteReveal => State.RevealCount < State.HoldAt ? "Skip ahead"
            : State.RevealCount < State.RevealOrder.Count ? "Reveal the deciding vote" : "Announce the result",
        Phase.Banished => engine.ShowMustEnd ? "Roll the credits"
            : State.IsFinale ? "Keep talking"
            : engine.FinaleIsDue ? "Begin {finale}"
            : engine.AdvertIsDue ? "Go to {advert}" : "Nightfall",
        Phase.HotSeat => State.LieTest!.Answers.Count > 0 && !State.LieTest.Revealed ? "Count the lies" : "Back to the debate",
        Phase.Advert => "Vote on the advert",
        Phase.AdvertVote => "Show the winner",
        Phase.AdvertResult => "Nightfall",
        Phase.Night => "Wake the ghosts",
        Phase.Ghosts => "Show the messages",
        Phase.Messages => "Morning comes",
        Phase.Morning or Phase.Footage => engine.ShowMustEnd ? "Roll the credits"
            : engine.FinaleIsDue ? "Begin {finale}"
            : State.Phase == Phase.Morning && engine.LastNightsFootage != null ? "Play the camera footage" : "Start the day",
        Phase.Credits => "Hand out the awards",
        Phase.Choice => "Lock the choices",
        Phase.ChoiceReveal => State.RevealCount < State.HoldAt ? "Skip ahead"
            : State.RevealCount < State.Choices.Count ? "Reveal the last choice"
            : State.Choices.All(c => c.End) ? "Reveal the truth" : "Vote again",
        _ => "Back to the lobby"
    });
}
