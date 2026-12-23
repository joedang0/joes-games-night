using System.Globalization;

namespace TheHaunting.Game;

/// <summary>Sets up and scores the group challenge that opens each round.</summary>
public class Challenges(SharedContent content, GameHistory history, Random random)
{
    private const int Boxes = 12;
    private const int MaxDrawingPoints = 4000;
    private const int DrawingSize = 1000;
    private const int Stake = 100;
    private const double ShortestTap = 8.5;
    private const double LongestTap = 11.5;
    private const string PutIn = "in";
    private const string Steal = "steal";

    /// <summary>A bomb held this long moves on by itself, so a sleeping phone can't end the game.</summary>
    private static readonly TimeSpan LongestHold = TimeSpan.FromSeconds(10);

    public static readonly string[] Wires = ["red", "blue", "green", "yellow", "white", "purple"];

    /// <summary>Null for challenges that wait for the host to start them.</summary>
    public static int? Seconds(ChallengeKind kind) => kind switch
    {
        ChallengeKind.PassTheBomb or ChallengeKind.TenSeconds => null,
        ChallengeKind.DeadAir or ChallengeKind.CutTheWire => 120,
        ChallengeKind.CastingCall => 90,
        ChallengeKind.MostLikely or ChallengeKind.PrizePot => 60,
        _ => 75
    };

    public static string Title(ChallengeKind kind) => kind switch
    {
        ChallengeKind.WrongPicture => "Wrong Picture",
        ChallengeKind.DeadAir => "Dead Air",
        ChallengeKind.Blackout => "Blackout",
        ChallengeKind.PassTheBomb => "Pass the Bomb",
        ChallengeKind.PrizePot => "The Prize Pot",
        ChallengeKind.CastingCall => "Casting Call",
        ChallengeKind.TenSeconds => "Ten Seconds to Air",
        ChallengeKind.CutTheWire => "Cut the Wire",
        _ => "Most Likely To"
    };

    public static string[] Rules(ChallengeKind kind) => kind switch
    {
        ChallengeKind.WrongPicture =>
        [
            "Draw what your phone tells you to. No talking, and don't say what yours is.",
            "Every murderer has been sent the wrong picture, and so has at least one innocent person. Nobody knows if theirs is wrong."
        ],
        ChallengeKind.DeadAir =>
        [
            "Get us back on air by entering the code. Every phone shows one digit, and each digit is shared by at least two people. Say yours out loud.",
            "One innocent phone has bad reception and shows the wrong digit. The murderers can see their true digit, and can lie about it."
        ],
        ChallengeKind.Blackout =>
        [
            "Memorise the picture on the TV. The lights will go out, and one box will change.",
            "Talk it over, then answer on your own phone. More than half of you must be right. The murderers already know the answer, and may not be helpful."
        ],
        ChallengeKind.PassTheBomb =>
        [
            "There's a bomb hopping between your phones. When you've got it, tap somebody who hasn't had it yet.",
            "Everyone must hold it once before it goes off, so tell each other who's had it. Hold it for ten seconds and it jumps by itself.",
            "The murderers can see how long is left, and they'd love to hear it go bang."
        ],
        ChallengeKind.PrizePot =>
        [
            $"You each have £{Stake}. Secretly put it in the pot, or steal £{Stake} from the pot instead.",
            "If the pot reaches the target, you win a clue. But anyone who steals can't be murdered tonight.",
            "We'll only show the total, so if it's short, somebody has some explaining to do."
        ],
        ChallengeKind.CastingCall =>
        [
            "It's audition time. Pull the face your phone describes, take a selfie, and don't say what yours is.",
            "Every murderer has been sent the wrong part, and so has at least one innocent person. Nobody innocent knows if theirs is wrong."
        ],
        ChallengeKind.TenSeconds =>
        [
            "We're on air in ten seconds, but the clock is broken. It shows the first three, then goes dark.",
            "Tap your phone when you think ten seconds are up. No counting out loud, and hide your screen.",
            $"At least half of you must tap between {ShortestTap} and {LongestTap} seconds. The murderers may get it wrong on purpose."
        ],
        ChallengeKind.CutTheWire =>
        [
            "One of these six wires is safe to cut. Every phone has a list of three it could be. Read yours out, then vote on your phone.",
            "Every murderer's list is wrong, and so is one innocent person's. The safe wire isn't on a wrong list.",
            "The wire with the most votes gets cut. If it's a tie, nothing gets cut and you lose."
        ],
        _ =>
        [
            "Three questions about the people in this room. Answer in secret, without conferring.",
            "The room must agree on at least two of them. The murderers would rather you didn't."
        ]
    };

    public Challenge Create(List<Player> living, List<string> used)
    {
        var kind = history.Pick(Enum.GetValues<ChallengeKind>(), k => "challenge:" + k, used, random);
        var challenge = new Challenge { Kind = kind };
        switch (kind)
        {
            case ChallengeKind.WrongPicture: SetUpWrongPicture(challenge, living, used); break;
            case ChallengeKind.DeadAir: SetUpDeadAir(challenge, living); break;
            case ChallengeKind.Blackout: SetUpBlackout(challenge, living); break;
            case ChallengeKind.PrizePot: SetUpPrizePot(challenge, living); break;
            case ChallengeKind.CastingCall: SetUpCastingCall(challenge, living, used); break;
            case ChallengeKind.CutTheWire: SetUpCutTheWire(challenge, living); break;
            case ChallengeKind.MostLikely:
                return CreateMostLikely(living.Count, Enumerable.Range(0, 3)
                    .Select(_ => history.Pick(content.MostLikely, q => "likely:" + q, used, random)));
        }
        return challenge;
    }

    public static Challenge CreateMostLikely(int living, IEnumerable<string> questions) => new()
    {
        Kind = ChallengeKind.MostLikely,
        Questions = questions.ToList(),
        Needed = Math.Max(2, (int)Math.Ceiling(living * 0.4))
    };

    private void SetUpWrongPicture(Challenge challenge, List<Player> living, List<string> used)
    {
        GiveSomeTheWrongPrompt(challenge, living, history.Pick(content.DrawingPairs, p => "drawing:" + p[0], used, random));
    }

    private void SetUpCastingCall(Challenge challenge, List<Player> living, List<string> used)
    {
        GiveSomeTheWrongPrompt(challenge, living, history.Pick(content.FacePairs, p => "face:" + p[0], used, random));
    }

    private void GiveSomeTheWrongPrompt(Challenge challenge, List<Player> living, string[] pair)
    {
        var (right, wrong) = random.Next(2) == 0 ? (pair[0], pair[1]) : (pair[1], pair[0]);
        var unlucky = Shuffle(living.Where(p => p.Role != Role.Murderer)).Take(random.Next(1, 3)).ToHashSet();
        foreach (var player in living)
        {
            challenge.Private[player.Id] = player.Role == Role.Murderer || unlucky.Contains(player) ? wrong : right;
        }
    }

    /// <summary>Leaves room for a quarter of the group to steal and still win.</summary>
    private static void SetUpPrizePot(Challenge challenge, List<Player> living)
    {
        var thievesAllowed = Math.Max(1, living.Count / 4);
        challenge.Needed = Stake * (living.Count - 2 * thievesAllowed);
    }

    private void SetUpCutTheWire(Challenge challenge, List<Player> living)
    {
        challenge.SafeWire = random.Next(Wires.Length);
        var safe = Wires[challenge.SafeWire];
        var unlucky = Shuffle(living.Where(p => p.Role != Role.Murderer)).FirstOrDefault();
        foreach (var player in living)
        {
            var isWrong = player.Role == Role.Murderer || player == unlucky;
            var others = Shuffle(Wires.Where(w => w != safe)).Take(isWrong ? 3 : 2);
            var list = Shuffle(isWrong ? others : others.Append(safe));
            challenge.Private[player.Id] = $"It's {list[0]}, {list[1]} or {list[2]}";
        }
    }

    // ---------- Challenges the host starts ----------

    public static bool NeedsStart(Challenge challenge) => Seconds(challenge.Kind) == null && challenge.StartedAt == null;

    /// <summary>Returns the seconds until the bomb goes off, or null when there's nothing to count down.</summary>
    public int? Start(Challenge challenge, List<Player> living)
    {
        challenge.StartedAt = DateTime.UtcNow;
        if (challenge.Kind != ChallengeKind.PassTheBomb)
        {
            return null;
        }
        MoveBomb(challenge, living[random.Next(living.Count)], jumped: false);
        return living.Count * 4 + random.Next(4, 19);
    }

    private static void MoveBomb(Challenge challenge, Player holder, bool jumped)
    {
        challenge.HolderId = holder.Id;
        challenge.HeldSince = DateTime.UtcNow;
        challenge.Passes.Add(new BombPass(holder.Id, jumped));
    }

    /// <summary>Moves the bomb on by itself, or finishes when it goes off or has reached everyone. Returns true if anything changed.</summary>
    public bool TickBomb(Challenge challenge, List<Player> living, double secondsLeft, bool paused)
    {
        if (paused)
        {
            challenge.HeldSince = DateTime.UtcNow;
            return false;
        }
        if (secondsLeft <= 0 || EveryoneHasHeld(challenge, living))
        {
            challenge.BombIsFinished = true;
            return true;
        }
        var holderHasLeft = living.All(p => p.Id != challenge.HolderId);
        if (!holderHasLeft && DateTime.UtcNow - challenge.HeldSince < LongestHold)
        {
            return false;
        }
        var others = living.Where(p => p.Id != challenge.HolderId).ToList();
        MoveBomb(challenge, others[random.Next(others.Count)], jumped: true);
        return true;
    }

    public static bool EveryoneHasHeld(Challenge challenge, List<Player> living) => living.All(p => HasHeld(challenge, p));

    public static bool HasHeld(Challenge challenge, Player player) => challenge.Passes.Any(p => p.PlayerId == player.Id);

    private static string? PassBomb(Challenge challenge, Player player, List<string> answers, List<Player> living)
    {
        if (challenge.StartedAt == null || challenge.BombIsFinished || challenge.HolderId != player.Id)
        {
            return "You haven't got the bomb.";
        }
        var target = living.FirstOrDefault(p => answers.Count == 1 && p.Id == answers[0] && p != player);
        if (target == null)
        {
            return "You can't pass it to them.";
        }
        MoveBomb(challenge, target, jumped: false);
        challenge.BombIsFinished = EveryoneHasHeld(challenge, living);
        return null;
    }

    private static string? Tap(Challenge challenge, Player player)
    {
        if (challenge.StartedAt == null)
        {
            return "The clock hasn't started yet.";
        }
        if (!challenge.Answers.TryAdd(player.Id, [(DateTime.UtcNow - challenge.StartedAt.Value).TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)]))
        {
            return "You've already tapped.";
        }
        return null;
    }

    private void SetUpDeadAir(Challenge challenge, List<Player> living)
    {
        var digits = Math.Max(2, living.Count / 2);
        challenge.Code = string.Concat(Enumerable.Range(0, digits).Select(_ => random.Next(10)));
        var shuffled = Shuffle(living);
        var badReception = shuffled.FirstOrDefault(p => p.Role != Role.Murderer);
        for (var i = 0; i < shuffled.Count; i++)
        {
            var position = i % digits;
            var digit = challenge.Code[position] - '0';
            if (shuffled[i] == badReception)
            {
                digit = (digit + random.Next(1, 10)) % 10;
            }
            challenge.Private[shuffled[i].Id] = $"Digit {position + 1} is {digit}";
        }
        challenge.OperatorId = Shuffle(living)[0].Id;
    }

    private void SetUpBlackout(Challenge challenge, List<Player> living)
    {
        var pictures = Shuffle(content.Pictures);
        challenge.Before = pictures.Take(Boxes).ToList();
        challenge.After = challenge.Before.ToList();
        challenge.ChangedBox = random.Next(Boxes);
        challenge.After[challenge.ChangedBox] = pictures[Boxes];
        foreach (var player in living)
        {
            challenge.Private[player.Id] = player.Role == Role.Murderer
                ? $"Box {challenge.ChangedBox + 1} is the one that changes."
                : "Watch the TV and remember every box.";
        }
    }

    // ---------- Answers ----------

    public string? SubmitAnswers(Challenge challenge, Player player, List<string> answers, List<Player> living)
    {
        if (challenge.Kind == ChallengeKind.PassTheBomb)
        {
            return PassBomb(challenge, player, answers, living);
        }
        if (challenge.Kind == ChallengeKind.TenSeconds)
        {
            return Tap(challenge, player);
        }
        var valid = challenge.Kind switch
        {
            ChallengeKind.PrizePot => answers is [PutIn] or [Steal],
            ChallengeKind.CutTheWire => answers.Count == 1 && int.TryParse(answers[0], out var wire) && wire >= 0 && wire < Wires.Length,
            ChallengeKind.DeadAir => player.Id == challenge.OperatorId
                && answers.Count == 1 && answers[0].Length == challenge.Code.Length && answers[0].All(char.IsAsciiDigit),
            ChallengeKind.Blackout => answers.Count == 1 && int.TryParse(answers[0], out var box) && box is >= 0 and < Boxes,
            ChallengeKind.MostLikely => answers.Count == challenge.Questions.Count && answers.All(a => living.Any(p => p.Id == a)),
            _ => false
        };
        if (!valid)
        {
            return "That answer isn't complete.";
        }
        challenge.Answers[player.Id] = answers;
        return null;
    }

    public string? SubmitDrawing(Challenge challenge, Player player, List<List<int>> strokes)
    {
        if (challenge.Kind is not (ChallengeKind.WrongPicture or ChallengeKind.CastingCall))
        {
            return "There's nothing to draw.";
        }
        if (!IsValidDrawing(strokes))
        {
            return InvalidDrawing;
        }
        challenge.Drawings[player.Id] = strokes;
        challenge.Auditions.Remove(player.Id);
        return null;
    }

    public static string? SubmitAudition(Challenge challenge, Player player)
    {
        if (challenge.Kind != ChallengeKind.CastingCall)
        {
            return "There's no audition.";
        }
        challenge.Auditions[player.Id] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        challenge.Drawings.Remove(player.Id);
        return null;
    }

    public const string InvalidDrawing = "Draw something first, but keep it simple.";

    public static bool IsValidDrawing(List<List<int>> strokes) =>
        strokes.Sum(s => s.Count) is > 0 and <= MaxDrawingPoints && strokes.All(s => s.Count % 2 == 0 && s.All(n => n is >= 0 and <= DrawingSize));

    public static bool IsExpected(Challenge challenge, Player player) => player.Alive && challenge.Kind switch
    {
        ChallengeKind.DeadAir => player.Id == challenge.OperatorId,
        ChallengeKind.PassTheBomb => false,
        ChallengeKind.TenSeconds => challenge.StartedAt != null,
        _ => true
    };

    public static bool HasAnswered(Challenge challenge, Player player) =>
        challenge.Answers.ContainsKey(player.Id) || challenge.Drawings.ContainsKey(player.Id) || challenge.Auditions.ContainsKey(player.Id);

    /// <summary>Wrong Picture and Casting Call have no winner, because the pictures are the evidence.</summary>
    public static bool? Score(Challenge challenge, List<Player> living) => challenge.Kind switch
    {
        ChallengeKind.WrongPicture or ChallengeKind.CastingCall => null,
        ChallengeKind.PassTheBomb => EveryoneHasHeld(challenge, living),
        ChallengeKind.PrizePot => Pot(challenge) >= challenge.Needed,
        ChallengeKind.TenSeconds => TapTimes(challenge).Count(t => t.Seconds is >= ShortestTap and <= LongestTap) * 2 >= living.Count,
        ChallengeKind.CutTheWire => CutWire(challenge) == challenge.SafeWire,
        ChallengeKind.DeadAir => challenge.Answers.Values.Any(a => a[0] == challenge.Code),
        ChallengeKind.Blackout => CorrectAnswers(challenge) * 2 > living.Count,
        _ => TopAnswers(challenge).Count(t => t.Votes >= challenge.Needed) >= 2
    };

    /// <summary>One or two lines of evidence, shown with the result and during the debate.</summary>
    public static string? Recap(Challenge challenge, List<Player> living)
    {
        string Name(string id) => living.FirstOrDefault(p => p.Id == id)?.Name ?? "Somebody";
        switch (challenge.Kind)
        {
            case ChallengeKind.PassTheBomb when challenge.StartedAt != null:
                var missed = living.Where(p => !HasHeld(challenge, p)).Select(p => p.Name).ToList();
                return missed.Count == 0
                    ? "The bomb reached everyone in time."
                    : $"The bomb went off on {Name(challenge.HolderId!)}. It never reached {GameEngine.JoinNames(missed)}.";
            case ChallengeKind.PrizePot:
                return $"The pot had £{Pot(challenge)}. You needed £{challenge.Needed}.";
            case ChallengeKind.TenSeconds when challenge.Answers.Count > 0:
                var worst = TapTimes(challenge)[^1];
                return $"Furthest from ten seconds: {Name(worst.PlayerId)}, at {worst.Seconds.ToString("0.0", CultureInfo.InvariantCulture)}.";
            case ChallengeKind.CutTheWire:
                var cut = CutWire(challenge);
                return $"{(cut == null ? "You didn't agree on a wire." : $"You cut the {Wires[cut.Value]} wire.")} The safe one was {Wires[challenge.SafeWire]}.";
            default:
                return null;
        }
    }

    public static int Pot(Challenge challenge) =>
        Math.Max(0, Stake * challenge.Answers.Values.Sum(a => a[0] == PutIn ? 1 : -1));

    /// <summary>Whoever stole from the pot is hiding the money tonight, so they can't be found.</summary>
    public static bool IsHidingTonight(Challenge? challenge, string? playerId) =>
        challenge?.Kind == ChallengeKind.PrizePot && playerId != null && challenge.Answers.GetValueOrDefault(playerId)?[0] == Steal;

    /// <summary>Closest to ten seconds first.</summary>
    public static List<(string PlayerId, double Seconds)> TapTimes(Challenge challenge) => challenge.Answers
        .Select(a => (a.Key, double.Parse(a.Value[0], CultureInfo.InvariantCulture)))
        .OrderBy(t => Math.Abs(t.Item2 - 10))
        .ToList();

    /// <summary>The wire with the most votes, or null if it's a tie or nobody voted.</summary>
    public static int? CutWire(Challenge challenge)
    {
        var top = challenge.Answers.Values.GroupBy(a => a[0]).OrderByDescending(g => g.Count()).Take(2).ToList();
        return top.Count == 0 || (top.Count == 2 && top[0].Count() == top[1].Count()) ? null : int.Parse(top[0].Key);
    }

    public static int CorrectAnswers(Challenge challenge) =>
        challenge.Answers.Values.Count(a => a[0] == challenge.ChangedBox.ToString());

    public static List<(string Question, List<string> PlayerIds, int Votes)> TopAnswers(Challenge challenge) =>
        challenge.Questions.Select((question, i) =>
        {
            var groups = challenge.Answers.Values.GroupBy(a => a[i]).ToList();
            var most = groups.Count == 0 ? 0 : groups.Max(g => g.Count());
            return (question, groups.Where(g => g.Count() == most).Select(g => g.Key).ToList(), most);
        }).ToList();

    private List<T> Shuffle<T>(IEnumerable<T> items)
    {
        var array = items.ToArray();
        random.Shuffle(array);
        return array.ToList();
    }
}
