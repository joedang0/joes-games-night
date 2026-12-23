using TheHaunting.Game;

namespace TheHaunting.Quiz;

/// <summary>Builds what each screen may know. Each half of a question only ever goes to the phone that should have it, and the TV gets no answers until they're given away.</summary>
public class QuizViews(QuizEngine engine)
{
    private QuizState State => engine.State;
    private bool HasQuestion => State.Phase is QuizPhase.Stake or QuizPhase.Pick or QuizPhase.Question or QuizPhase.Reveal;

    public Dictionary<string, object?> Tv() => Public();

    public Dictionary<string, object?> ForPlayer(Player player)
    {
        var view = Public();
        var team = engine.TeamOf(player.Id);
        view["you"] = new { player.Id, player.RetakeRequested };
        view["teamId"] = team?.Id;
        view["partners"] = team == null ? null : engine.Members(team).Where(p => p != player).Select(p => p.Name);
        view["waiting"] = engine.IsWaitingFor(player.Id);
        view["task"] = team == null ? null : TaskFor(player, team);
        return view;
    }

    private object? TaskFor(Player player, Team team)
    {
        if (State.Phase is QuizPhase.Ready or QuizPhase.Describe)
        {
            var isYourTeam = team.Id == State.DescribingTeamId;
            var isDescriber = player.Id == engine.DescriberId;
            return new
            {
                Role = isDescriber ? "describe" : isYourTeam ? "guess" : "listen",
                Describer = NameOf(engine.DescriberId),
                CardNumber = State.Cards.Count,
                Card = isDescriber || !isYourTeam ? CardView(engine.CurrentCard) : null
            };
        }
        if (State.Phase == QuizPhase.Dash && engine.DashOf(player.Id) is { } dash)
        {
            var isRunning = engine.RunnerOf(dash) == player.Id;
            return new { IsRunning = isRunning, Runner = NameOf(engine.RunnerOf(dash)), dash.Position, dash.Right, Statement = isRunning ? engine.CurrentStatement(dash)?.Text : null };
        }
        if (engine.TurnOf(player.Id) is not { } turn || !HasQuestion)
        {
            return null;
        }
        var isLead = engine.IsLead(turn, player.Id);
        var isAnswerer = engine.IsAnswerer(turn, player.Id);
        var victim = State.Phase == QuizPhase.Pick ? engine.VictimOf(player.Id) : null;
        var isOpen = State.Phase == QuizPhase.Question;
        var canRead = isOpen && (engine.Round == QuizRound.SplitScreen ? isLead : isAnswerer);
        var chosen = turn.Choices.TryGetValue(engine.Round == QuizRound.Snap ? player.Id : team.Id, out var option) ? option : (int?)null;
        return new
        {
            IsLead = isLead,
            IsAnswerer = isAnswerer,
            Topic = engine.Round == QuizRound.BackYourPartner && (isLead || isOpen) || engine.Round == QuizRound.Sabotage && isOpen ? turn.Question?.Topic : null,
            Question = canRead ? turn.Question?.Text ?? turn.NumberQuestion?.Text : null,
            Unit = isOpen ? turn.NumberQuestion?.Unit : null,
            Options = isOpen && isAnswerer && turn.Question is { } question ? turn.Order.Select(i => new { Id = i, Text = question.Options[i] }) : null,
            Chosen = chosen,
            Guess = turn.Guesses.TryGetValue(player.Id, out var guess) ? guess : (long?)null,
            turn.Stake,
            Stakes = State.Phase == QuizPhase.Stake && isLead ? QuizEngine.Stakes : null,
            Victim = victim == null ? null : new { Name = TeamName(victim.TeamId), victim.Topics, victim.Topic },
            IsRight = State.IsShown ? engine.IsRight(turn) : (bool?)null,
            Gain = State.IsShown ? State.Gains.GetValueOrDefault(team.Id) : (int?)null
        };
    }

    public Dictionary<string, object?> ForHost(IReadOnlySet<string> connectedIds, bool canGoBack)
    {
        var view = Public();
        view["script"] = Script();
        view["step"] = engine.Step;
        view["nextLabel"] = NextLabel();
        view["canGoBack"] = canGoBack;
        view["canSkip"] = HasQuestion && !State.IsShown || State.Phase is QuizPhase.Ready or QuizPhase.Describe;
        view["secrets"] = HasQuestion ? State.Turns.Where(t => t.Question != null || t.NumberQuestion != null)
            .GroupBy(t => t.Question?.Text ?? t.NumberQuestion!.Text)
            .Select(g => new
            {
                For = engine.Round == QuizRound.Sabotage ? TeamName(g.First().TeamId) : null,
                Question = g.Key,
                Answer = g.First().Question is { } q ? q.Options[q.Correct] : NumberText(g.First().NumberQuestion!)
            }) : null;
        view["card"] = CardView(engine.CurrentCard);
        view["allPlayers"] = engine.Players.Select(p => new
        {
            p.Id,
            Connected = connectedIds.Contains(p.Id),
            Waiting = engine.IsWaitingFor(p.Id),
            HasPhoto = p.PhotoVersion > 0,
            p.RetakeRequested
        });
        return view;
    }

    private Dictionary<string, object?> Public()
    {
        var info = QuizEngine.Rounds[engine.Round];
        var takingPart = State.Phase switch
        {
            QuizPhase.Question when engine.Round is QuizRound.SplitScreen or QuizRound.BackYourPartner => engine.Players.Where(p => engine.TurnOf(p.Id) is { } t && engine.IsAnswerer(t, p.Id)).ToList(),
            QuizPhase.Stake => engine.Players.Where(p => engine.TurnOf(p.Id) is { } t && engine.IsLead(t, p.Id)).ToList(),
            QuizPhase.Pick or QuizPhase.Question => engine.Players.Where(p => engine.TurnOf(p.Id) != null).ToList(),
            _ => null
        };
        return new Dictionary<string, object?>
        {
            ["game"] = "quiz",
            ["phase"] = State.Phase,
            ["round"] = new { Id = engine.Round, info.Title, info.Rule, Number = State.RoundIndex + 1, Total = QuizEngine.Rounds.Count },
            ["number"] = State.Number,
            ["questions"] = engine.QuestionsInRound,
            ["isShown"] = State.IsShown,
            ["tutorial"] = State.IsPractice ? new { Tip = Tip() } : null,
            ["paused"] = engine.IsPaused,
            ["players"] = engine.Players.Select(p => new { p.Id, p.Name, FullName = p.Name, Photo = PhotoOf(p), Alive = true }),
            ["timer"] = engine.HasTimer ? new { Seconds = engine.SecondsLeft, Paused = engine.IsPaused } : null,
            ["ready"] = takingPart == null ? null : new { Done = takingPart.Count(p => !engine.IsWaitingFor(p.Id)), Total = takingPart.Count },
            ["teams"] = engine.Teams.Select(TeamView),
            ["standings"] = engine.Standings().Select(t => t.Id),
            ["question"] = QuestionView(),
            ["describing"] = State.Phase is QuizPhase.Ready or QuizPhase.Describe or QuizPhase.TurnOver ? new
            {
                TeamId = State.DescribingTeamId,
                DescriberId = engine.DescriberId,
                // Only finished cards, as the one guessing can see the TV.
                Cards = State.Cards.Where(c => c.Result != CardResult.Waiting).Select(c => new { c.Word, c.Result, BuzzedBy = NameOf(c.BuzzedById) })
            } : null
        };
    }

    private object TeamView(Team team)
    {
        var turn = HasQuestion ? State.Turns.FirstOrDefault(t => t.TeamId == team.Id) : null;
        var dash = State.Phase is QuizPhase.Dash or QuizPhase.Winner or QuizPhase.PracticeOver ? State.Dashes.FirstOrDefault(d => d.TeamId == team.Id) : null;
        var members = engine.Members(team);
        var isGivenAway = State.Phase == QuizPhase.Reveal;
        return new
        {
            team.Id,
            Name = Splice(members),
            team.Colour,
            MemberIds = members.Select(p => p.Id),
            team.Score,
            Gain = State.IsShown ? State.Gains.GetValueOrDefault(team.Id) : (int?)null,
            IsIn = turn != null && !members.Any(p => engine.IsWaitingFor(p.Id)),
            Stake = State.Phase is QuizPhase.Question or QuizPhase.Reveal ? turn?.Stake : null,
            // Snap answers belong to each head, and the rest to the whole monster.
            Answers = isGivenAway && turn?.Question is { } q ? turn.Choices.Select(c => new { PlayerId = c.Key == team.Id ? null : c.Key, Text = q.Options[c.Value] }) : null,
            Guesses = isGivenAway && turn?.NumberQuestion != null ? turn.Guesses.Select(g => new { PlayerId = g.Key, Number = g.Value }) : null,
            Average = isGivenAway && turn != null ? QuizEngine.Average(turn) : null,
            IsRight = State.IsShown && turn?.Question != null ? engine.IsRight(turn) : (bool?)null,
            Topic = engine.Round == QuizRound.Sabotage && State.Phase is QuizPhase.Question or QuizPhase.Reveal ? turn?.Topic : null,
            Saboteur = turn?.SaboteurId is { } saboteurId ? TeamName(saboteurId) : null,
            OwnQuestion = engine.Round == QuizRound.Sabotage && isGivenAway ? turn?.Question?.Text : null,
            OwnAnswer = engine.Round == QuizRound.Sabotage && State.IsShown && turn?.Question is { } own ? own.Options[own.Correct] : null,
            RunnerId = dash == null ? null : engine.RunnerOf(dash),
            Right = dash?.Right,
            Wrong = dash?.Wrong
        };
    }

    private object? QuestionView()
    {
        if (!HasQuestion || State.Turns.FirstOrDefault() is not { } turn || engine.Round == QuizRound.Sabotage)
        {
            return null;
        }
        var isGivenAway = State.Phase == QuizPhase.Reveal;
        var canSee = isGivenAway || State.Phase == QuizPhase.Question && engine.Round != QuizRound.SplitScreen;
        return new
        {
            // The topic is only for whoever is betting until the bets are in.
            Topic = canSee ? turn.Question?.Topic : null,
            Text = canSee ? turn.Question?.Text ?? turn.NumberQuestion?.Text : null,
            Options = canSee && turn.Question is { } q ? q.Options : null,
            Correct = State.IsShown ? turn.Question?.Correct : null,
            Answer = State.IsShown && turn.NumberQuestion is { } n ? NumberText(n) : null
        };
    }

    private static string NumberText(NumberQuestion question) => question.IsYear ? question.Answer.ToString() : $"{question.Answer:N0} {question.Unit}".Trim();

    private static object? CardView(Card? card) => card == null ? null : new { card.Word, card.Banned };

    private string TeamName(string teamId) => State.Teams.FirstOrDefault(t => t.Id == teamId) is { } team ? Splice(engine.Members(team)) : "Nobody";

    /// <summary>The front of one name stitched to the back of another, like the monsters themselves.</summary>
    public static string Splice(IReadOnlyList<Player> members)
    {
        if (members.Count < 2)
        {
            return members.FirstOrDefault()?.Name ?? "Nobody";
        }
        var (front, back) = (members[0].Name, members[^1].Name);
        var name = front[..((front.Length + 1) / 2)] + back[(back.Length / 2)..].ToLowerInvariant();
        return name.Replace(" ", "");
    }

    private string? NameOf(string? playerId) => engine.Players.FirstOrDefault(p => p.Id == playerId)?.Name;

    private static string? PhotoOf(Player player) => player.PhotoVersion > 0 ? $"/photo/{player.Id}?v={player.PhotoVersion}" : null;

    private string? Tip() => State.Phase switch
    {
        QuizPhase.Teams => "You and your partner are now one monster. You win or lose together, but volts don't count in the practice.",
        QuizPhase.Intro => $"There are {QuizEngine.Rounds.Count} rounds. You'll get one quick go at each.",
        QuizPhase.Stake => "One of you can see the topic. Bet high if you think your partner will know it.",
        QuizPhase.Pick => "Agree with your partner, then tap the topic you think the other team will hate.",
        QuizPhase.Question => engine.Round switch
        {
            QuizRound.SplitScreen => "One phone has the question and the other has the answers. Read them out to each other.",
            QuizRound.NearestWins => "Each type a guess. If you think your partner will go too high, go low.",
            QuizRound.BackYourPartner => "Only the one with the answers can help now. Their partner has to keep quiet.",
            QuizRound.Snap => "No talking. You both have to get it right to score.",
            _ => "Work it out together. If you get it wrong, whoever picked your topic scores."
        },
        QuizPhase.Reveal when State.IsShown => "Right answers charge you up. Wrong ones get you slimed.",
        QuizPhase.Ready => "One partner describes and the other guesses out loud. Everybody else listens for banned words.",
        QuizPhase.Describe => "Rivals can see the banned words too. If you hear one, hit the buzzer.",
        QuizPhase.Dash => "True or false, quickly. Get one wrong, or three in a row right, and it's your partner's turn.",
        _ => null
    };

    private string NextLabel() => State.Phase switch
    {
        QuizPhase.Teams => State.IsPractice ? "Start the practice" : "Start the experiment",
        QuizPhase.Intro => "Begin the round",
        QuizPhase.Stake => "Close the bets",
        QuizPhase.Pick => "Send them the questions",
        QuizPhase.Question => "Stop the clock",
        QuizPhase.Reveal when !State.IsShown => "Show the answer",
        QuizPhase.Reveal when State.Number < engine.QuestionsInRound => "Next question",
        QuizPhase.Reveal => "Finish the round",
        QuizPhase.Ready => "Start their clock",
        QuizPhase.Describe => "Stop their turn",
        QuizPhase.TurnOver => State.IsPractice ? "Finish the round" : "Next",
        QuizPhase.Dash => "Stop the final",
        QuizPhase.Scores => "Next round",
        QuizPhase.PracticeOver when engine.Players.Count(p => !p.IsPretend) < QuizEngine.MinPlayers => "Back to the main menu",
        QuizPhase.PracticeOver => "Play the real game",
        _ => "Play again"
    };

    private List<string> Script()
    {
        var standings = engine.Standings();
        var leader = standings.Count > 0 ? Splice(engine.Members(standings[0])) : "Nobody";
        var describing = State.Teams.FirstOrDefault(t => t.Id == State.DescribingTeamId);
        return State.Phase switch
        {
            QuizPhase.Teams when State.IsPractice => ["Welcome to my laboratory. I've been doing some sewing.", "This is only a test, so nothing counts. Find your other head and sit next to them."],
            QuizPhase.Teams =>
            [
                "Welcome to my laboratory. I am the Doctor, and I've been doing some sewing.",
                "Each of you now shares a body with somebody else. Sadly, there was only one brain to go round, so you've got half each.",
                "Find your other head and sit together. Right answers earn volts, and tonight I bring the cleverest monster to life."
            ],
            QuizPhase.Intro => [$"Experiment {State.RoundIndex + 1}: {QuizEngine.Rounds[engine.Round].Title}.", .. Explanation()],
            QuizPhase.Stake => ["One of you can see a topic. How much do you trust your other head?", "No hints. Place your bets."],
            QuizPhase.Pick => ["Pick the topic your victims will hate the most.", "Whisper. They can hear you."],
            QuizPhase.Question => engine.Round switch
            {
                QuizRound.SplitScreen => ["Question on one phone, answers on the other. Talk!"],
                QuizRound.NearestWins => [State.Turns.FirstOrDefault()?.NumberQuestion?.Text ?? "", "A guess from each head, please."],
                QuizRound.Snap => [State.Turns.FirstOrDefault()?.Question?.Text ?? "", "No talking, and no kicking each other under the table."],
                QuizRound.BackYourPartner => [State.Turns.FirstOrDefault()?.Question?.Text ?? "", "If you placed the bet, not a word."],
                _ => ["Every monster has a different question, chosen by an enemy.", "Good luck."]
            },
            QuizPhase.Reveal when !State.IsShown => ["The answers are in. Stand well back."],
            QuizPhase.Reveal when State.Gains.Values.Any(v => v > 0) => ["It's working! Somebody's got a brain after all."],
            QuizPhase.Reveal => ["Nobody. I've stitched a room full of turnips."],
            QuizPhase.Ready => [$"Next on the slab: {(describing == null ? "nobody" : Splice(engine.Members(describing)))}.", $"{NameOf(engine.DescriberId) ?? "Somebody"} describes, and the other head guesses out loud.", "Everybody else, buzz if you hear a banned word."],
            QuizPhase.Describe => ["If somebody buzzes unfairly, you can put the volts back with the buttons below."],
            QuizPhase.TurnOver => [State.Cards.Count(c => c.Result == CardResult.Got) switch { 0 => "Not one. Remarkable.", 1 => "One word. A single, lonely word.", var n => $"{n} words. Not bad for half a brain." }],
            QuizPhase.Dash => ["Full power! Keep going until the clock stops."],
            QuizPhase.Scores => [$"{leader} has the most volts.", $"{QuizEngine.Rounds.Count - State.RoundIndex - 1} more to go."],
            QuizPhase.PracticeOver => ["That's how it works! The real thing has more of everything.", "Any questions before I throw the switch?"],
            _ => [$"It's alive! {leader} is the greatest thing I've ever sewn.", "Everybody else goes back in the spare parts drawer."]
        };
    }

    private string[] Explanation() => engine.Round switch
    {
        QuizRound.SplitScreen => ["One head has the question, and the other has the answers. You'll have to talk to each other.", $"{QuizEngine.RightPoints} volts if you're right, and {QuizEngine.FastestBonus} extra for the fastest."],
        QuizRound.NearestWins => ["The answer is a number. You each make a guess, and your monster's answer is halfway between.", $"The nearest gets {QuizEngine.NearestPoints} volts."],
        QuizRound.DontSayIt => ["One head describes a word, and the other guesses it. There are four words you can't say.", $"{QuizEngine.RightPoints} volts a word. Rivals, listen hard and hit the buzzer if they slip up."],
        QuizRound.BackYourPartner => ["One head sees the topic and bets on the other one knowing the answer.", "Get it right and you win the bet. Get it wrong and you lose it."],
        QuizRound.Snap => ["You both answer the same question, in secret and in silence.", $"{QuizEngine.SnapPoints} volts, but only if you're both right."],
        QuizRound.Sabotage => ["You choose the topic for another monster.", $"They get {QuizEngine.SurvivedPoints} volts if they survive. You get {QuizEngine.SabotagePoints} if they don't."],
        _ => ["This is it. The storm is overhead, and I need every volt you've got.", $"True or false, {QuizEngine.DashPoints} volts each. Get one wrong and your other head takes over."]
    };
}
