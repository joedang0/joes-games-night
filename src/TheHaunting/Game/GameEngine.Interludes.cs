namespace TheHaunting.Game;

/// <summary>Everything that interrupts the usual rounds: phone calls, camera footage, the advert, the lie detector and the awards.</summary>
public partial class GameEngine
{
    private const int AdvertRound = 2;
    private const int FirstLieDetectorRound = 2;

    private bool IsOrdinaryDebate => State.Phase == Phase.Debate && !State.IsFinale;

    /// <summary>False when today's banishment will lead straight to the finale, so a promise about tonight can't be kept.</summary>
    private bool NightWillFollow => !State.IsTutorial && Living.Count() - 1 > Finalists && State.Round < LastRound;

    // ---------- Monty's phone calls ----------

    public bool CanRingPhone => IsOrdinaryDebate && State.Call?.Round != State.Round;

    public string? RingPhone()
    {
        if (!CanRingPhone)
        {
            return "Monty calls once a day, during the debate.";
        }
        var reachable = Living.Where(p => CurrentEvent?.Effect != "silence" || p.Id != State.EventPlayerId).ToList();
        var fewestCalls = reachable.Min(p => p.CallsReceived);
        var player = Pick(reachable.Where(p => p.CallsReceived == fewestCalls));
        player.CallsReceived++;

        var kind = PickCallKind(player);
        var target = Pick(Living.Where(p => p != player && (CurrentEvent?.Effect != "immunity" || p.Id != State.EventPlayerId)));
        var text = history.Pick(Episode.Calls[kind.ToString().ToLowerInvariant()], l => EpisodeKey("call", l), State.Used, random)
            .Replace("{name}", target.Name);
        State.Call = new PhoneCall
        {
            Round = State.Round,
            PlayerId = player.Id,
            Kind = kind,
            TargetId = target.Id,
            Text = kind == CallKind.Tip ? text.Replace("{clue}", TrueClue(player)) : text
        };
        return null;
    }

    private CallKind PickCallKind(Player player)
    {
        var kinds = new List<CallKind> { CallKind.Bluff };
        if (player.Role != Role.Murderer)
        {
            kinds.AddRange([CallKind.Tip, CallKind.Tip]);
        }
        if (NightWillFollow && player.Role != Role.Murderer)
        {
            kinds.Add(CallKind.Bribe);
        }
        if (NightWillFollow && CurrentEvent?.Effect != "honestStation")
        {
            kinds.Add(CallKind.Threat);
        }
        return Pick(kinds);
    }

    public string? AnswerCall(Player player)
    {
        if (!IsOrdinaryDebate || State.Call is not { Answered: false } call || call.Round != State.Round || call.PlayerId != player.Id)
        {
            return "They've hung up.";
        }
        call.Answered = true;
        AddNote(player, $"Monty called: \"{call.Text}\"");
        return null;
    }

    public string? HangUp(Player player)
    {
        if (State.Call is { Answered: true } call && call.PlayerId == player.Id)
        {
            call.Finished = true;
        }
        return null;
    }

    /// <summary>Once the day's votes are known, Monty rewards or punishes whoever he called.</summary>
    private void SettleCall()
    {
        State.MontyProtectsId = null;
        State.MontySmearsId = null;
        if (State.Call is not { Answered: true } call || call.Round != State.Round || Find(call.PlayerId) is not { Alive: true } player)
        {
            return;
        }
        var votedForTarget = State.Ballots.Any(b => b.Round == call.Round && b.VoterId == player.Id && b.TargetId == call.TargetId);
        if (call.Kind == CallKind.Bribe && votedForTarget)
        {
            State.MontyProtectsId = player.Id;
            AddNote(player, "Monty is pleased. Nobody can murder you tonight.");
        }
        else if (call.Kind == CallKind.Threat && votedForTarget)
        {
            State.MontySmearsId = player.Id;
            AddNote(player, "You ignored Monty's warning. He's about to tell everyone not to trust you.");
        }
    }

    // ---------- Caught on camera ----------

    /// <summary>Shows one person who was out on business, if anyone was, beside somebody who only wanted a snack.</summary>
    private void RecordFootage()
    {
        if (State.Round % 2 != 0)
        {
            return;
        }
        var snacker = Living.FirstOrDefault(p => p.Id == State.DecoyId) ?? PickOrNull(Living.Where(p => p.Role is Role.Contestant or Role.Watcher));
        if (snacker == null)
        {
            return;
        }
        var other = PickOrNull(Living.Where(WasOnBusiness)) ?? PickOrNull(Living.Where(p => p != snacker && p.Role != Role.Murderer));
        if (other != null)
        {
            State.Footage.Add(new Footage(State.Round, Shuffle([snacker, other]).Select(p => p.Id).ToList()));
        }
    }

    private static bool WasOnBusiness(Player player) => player.Role is Role.Guard or Role.Murderer && player.Night?.TargetId != null;

    public Footage? LastNightsFootage => State.Footage.LastOrDefault(f => f.Round == State.Round);

    private bool LeftTheirRoom(Player player) =>
        player.Id == State.DecoyId || WasOnBusiness(player) || LastNightsFootage?.PlayerIds.Contains(player.Id) == true;

    private void BeginFootage()
    {
        var names = JoinNames(LastNightsFootage!.PlayerIds.Select(id => Find(id)!.Name));
        Enter(Phase.Footage, null,
            "One moment. Security has found some footage from last night.",
            $"That's {names}, out of their dressing rooms after dark.",
            "At least one of them only wanted a snack. The other may have been working, or murdering. We'll let them explain themselves.");
    }

    // ---------- Commercial break ----------

    public bool AdvertIsDue => State.Round == AdvertRound && State.Advert == null && Living.Count() >= 4;

    private void BeginAdvert()
    {
        var performers = PickRivals();
        var product = history.Pick(content.Shared.Products, p => "product:" + p, State.Used, random);
        State.Advert = new Advert { PlayerIds = performers.Select(p => p.Id).ToList(), Product = product };
        foreach (var player in State.Players)
        {
            player.AdvertVoteId = null;
        }
        Enter(Phase.Advert, 30,
            "We'll be right back, after this message from our sponsors.",
            $"{JoinNames(performers.Select(p => p.Name))}, on your feet. You have 30 seconds to sell us {product}.",
            "Perform it together. Everyone else will then choose the better one, and nobody can murder the winner tonight.");
    }

    /// <summary>Two people who voted for each other today, or failing that, one who voted for the other.</summary>
    private List<Player> PickRivals()
    {
        var votes = Shuffle(State.Ballots.Where(b => b.Round == State.Round && Find(b.VoterId) is { Alive: true } && Find(b.TargetId) is { Alive: true }));
        var rivals = votes.FirstOrDefault(v => votes.Any(o => o.VoterId == v.TargetId && o.TargetId == v.VoterId)) ?? votes.FirstOrDefault();
        return rivals == null ? Shuffle(Living).Take(2).ToList() : [Find(rivals.VoterId)!, Find(rivals.TargetId)!];
    }

    private void BeginAdvertVote() => Enter(Phase.AdvertVote, 30,
        "And cut! Everyone else, ghosts included, choose the better performer on your phones.");

    public bool CanJudgeAdvert(Player player) => player.Fate != Fate.Left && !State.Advert!.PlayerIds.Contains(player.Id);

    public string? SubmitAdvertVote(Player player, string performerId)
    {
        if (State.Phase != Phase.AdvertVote || !CanJudgeAdvert(player))
        {
            return "You can't vote on this advert.";
        }
        if (!State.Advert!.PlayerIds.Contains(performerId))
        {
            return "Pick one of the performers.";
        }
        player.AdvertVoteId = performerId;
        return null;
    }

    private void BeginAdvertResult()
    {
        var advert = State.Advert!;
        var scores = advert.PlayerIds.Where(id => Find(id)!.Alive)
            .ToDictionary(id => id, id => State.Players.Count(p => p.AdvertVoteId == id));
        if (scores.Count == 0)
        {
            Enter(Phase.AdvertResult, null, "The advert has been cancelled, and nobody wins.");
            return;
        }
        var best = scores.Where(s => s.Value == scores.Values.Max()).Select(s => s.Key).ToList();
        advert.WinnerId = Pick(best);
        var winner = Find(advert.WinnerId)!.Name;
        Enter(Phase.AdvertResult, null,
            best.Count > 1 ? $"It's a tie, so we tossed a coin. The winner is {winner}!" : $"The winner is {winner}!",
            $"Nobody can murder {winner} tonight.");
    }

    private bool WonTonightsAdvert(Player player) => State.Advert is { } advert && State.Round == AdvertRound + 1 && advert.WinnerId == player.Id;

    // ---------- Lie detector ----------

    public bool CanUseLieDetector => IsOrdinaryDebate && State.LieTest == null && State.Round >= FirstLieDetectorRound;

    public string? StartLieDetector(string playerId)
    {
        if (!CanUseLieDetector)
        {
            return "The lie detector works once per game, in a debate, from day 2.";
        }
        if (Find(playerId) is not { Alive: true } player)
        {
            return "Pick somebody living.";
        }
        var secondsLeft = SecondsLeft ?? 0;
        State.LieTest = new LieTest { PlayerId = playerId, Questions = LieDetectorQuestions(player), DebateSecondsLeft = secondsLeft };
        Enter(Phase.HotSeat, null,
            $"{player.Name}, take the hot seat. The machine is from 1983 and it's never been wrong, or cleaned.",
            "Read out each question. They answer out loud, and tap the same answer on their phone. They're allowed to lie.",
            "The machine then tells us how many lies it heard, but not which answers they were.");
        return null;
    }

    /// <summary>Only asks what the game knows for certain, and never the one question that would settle everything.</summary>
    private List<LieQuestion> LieDetectorQuestions(Player player)
    {
        var picked = player.Night?.TargetId;
        var asked = Find(State.VictimId) is { } victim && victim != player ? victim
            : random.Next(2) == 0 && Find(picked) is { } choice && choice != player ? choice
            : Pick(Living.Where(p => p != player));
        var third = player.CallsReceived > 0 && State.Call is { Answered: true } call && call.PlayerId == player.Id
            ? new LieQuestion("Did Monty give you a genuine tip on the phone?", call.Kind == CallKind.Tip)
            : new LieQuestion("On your phone last night, did you choose nobody at all?", picked == null);
        return
        [
            new LieQuestion("Do you have a secret job on this show?", player.Role != Role.Contestant),
            new LieQuestion($"On your phone last night, did you choose {asked.Name}?", picked == asked.Id),
            third
        ];
    }

    public string? SubmitLieAnswers(Player player, List<bool> answers)
    {
        if (State.Phase != Phase.HotSeat || State.LieTest!.PlayerId != player.Id || State.LieTest.Revealed)
        {
            return "You're not in the hot seat.";
        }
        if (answers.Count != State.LieTest.Questions.Count)
        {
            return "Answer every question.";
        }
        State.LieTest.Answers = answers;
        return null;
    }

    private void ContinueLieDetector()
    {
        var test = State.LieTest!;
        if (test.Answers.Count > 0 && !test.Revealed)
        {
            test.Revealed = true;
            State.Script = [$"The machine heard {CountOf(test.Lies, "lie")}.", "It won't say which. Back to the debate."];
            return;
        }
        if (!test.Revealed)
        {
            State.LieTest = null;
        }
        Enter(Phase.Debate, (int)Math.Max(60, test.DebateSecondsLeft), "Back to the debate. Do you believe them?");
    }

    private static string CountOf(int count, string thing) => count switch
    {
        0 => $"no {thing}s",
        1 => $"one {thing}",
        _ => $"{count} {thing}s"
    };

    // ---------- Awards ----------

    private void BeginAwards()
    {
        State.Awards = ChooseAwards();
        Enter(Phase.Awards, null, State.Awards.Select(a => $"{a.Title}: {Find(a.PlayerId)!.Name}. {a.Reason}")
            .Prepend("Before you go, it's time for tonight's awards.").ToArray());
    }

    private List<Award> ChooseAwards()
    {
        var awards = new List<Award>();
        var murderers = State.Players.Where(p => p.Role == Role.Murderer).ToList();
        var innocents = State.Players.Where(p => p.Role != Role.Murderer).ToList();
        var ballots = State.Ballots.Where(b => !b.IsRevote).ToList();
        int VotesAgainst(Player player) => ballots.Count(b => b.TargetId == player.Id);
        int VotesBy(Player player, Role role) => ballots.Count(b => b.VoterId == player.Id && (Find(b.TargetId)!.Role == Role.Murderer) == (role == Role.Murderer));

        var survivor = murderers.Where(p => p.Alive).MinBy(VotesAgainst);
        if (survivor != null)
        {
            awards.Add(new Award("Best liar", survivor.Id, VotesAgainst(survivor) == 0
                ? "Got away with murder, and nobody ever voted for them."
                : $"Got away with murder, with only {CountOf(VotesAgainst(survivor), "vote")} against them."));
        }
        else
        {
            var caught = murderers.MaxBy(VotesAgainst)!;
            awards.Add(new Award("Worst liar", caught.Id, $"Collected {CountOf(VotesAgainst(caught), "vote")}, and earned every one."));
        }
        AddBest("Most wrongly accused", innocents, VotesAgainst, votes => $"Completely innocent, and got {CountOf(votes, "vote")} anyway.");
        AddBest("Worst judge of character", innocents, p => VotesBy(p, Role.Contestant), votes => $"Voted for an innocent person {CountOfTimes(votes)}.");
        AddBest("Sharpest eye", innocents, p => VotesBy(p, Role.Murderer), votes => $"Voted for a murderer {CountOfTimes(votes)}.");
        if (Find(State.Advert?.WinnerId) is { } star)
        {
            awards.Add(new Award("Star of the small screen", star.Id, $"Nobody will ever forget their work for {State.Advert!.Product}."));
        }
        return awards;

        void AddBest(string title, List<Player> players, Func<Player, int> score, Func<int, string> reason)
        {
            var winner = Shuffle(players).OrderByDescending(score).ThenBy(p => awards.Count(a => a.PlayerId == p.Id)).First();
            if (score(winner) > 0)
            {
                awards.Add(new Award(title, winner.Id, reason(score(winner))));
            }
        }
    }

    private static string CountOfTimes(int count) => count switch
    {
        1 => "once",
        2 => "twice",
        _ => $"{count} times"
    };
}
