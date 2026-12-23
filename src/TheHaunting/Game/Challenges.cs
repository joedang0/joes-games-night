namespace TheHaunting.Game;

/// <summary>Sets up and scores the group challenge that opens each round.</summary>
public class Challenges(SharedContent content, GameHistory history, Random random)
{
    private const int Boxes = 12;
    private const int MaxDrawingPoints = 4000;
    private const int DrawingSize = 1000;

    public static int Seconds(ChallengeKind kind) => kind switch
    {
        ChallengeKind.DeadAir => 120,
        ChallengeKind.MostLikely => 60,
        _ => 75
    };

    public static string Title(ChallengeKind kind) => kind switch
    {
        ChallengeKind.WrongPicture => "Wrong Picture",
        ChallengeKind.DeadAir => "Dead Air",
        ChallengeKind.Blackout => "Blackout",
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
            case ChallengeKind.MostLikely: SetUpMostLikely(challenge, living, used); break;
        }
        return challenge;
    }

    private void SetUpWrongPicture(Challenge challenge, List<Player> living, List<string> used)
    {
        var pair = history.Pick(content.DrawingPairs, p => "drawing:" + p[0], used, random);
        var (right, wrong) = random.Next(2) == 0 ? (pair[0], pair[1]) : (pair[1], pair[0]);
        var unlucky = Shuffle(living.Where(p => p.Role != Role.Murderer)).Take(random.Next(1, 3)).ToHashSet();
        foreach (var player in living)
        {
            challenge.Private[player.Id] = player.Role == Role.Murderer || unlucky.Contains(player) ? wrong : right;
        }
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

    private void SetUpMostLikely(Challenge challenge, List<Player> living, List<string> used)
    {
        challenge.Questions = Enumerable.Range(0, 3)
            .Select(_ => history.Pick(content.MostLikely, q => "likely:" + q, used, random))
            .ToList();
        challenge.Needed = Math.Max(2, (int)Math.Ceiling(living.Count * 0.4));
    }

    public string? SubmitAnswers(Challenge challenge, Player player, List<string> answers, List<Player> living)
    {
        var valid = challenge.Kind switch
        {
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
        if (challenge.Kind != ChallengeKind.WrongPicture)
        {
            return "There's nothing to draw.";
        }
        if (!IsValidDrawing(strokes))
        {
            return InvalidDrawing;
        }
        challenge.Drawings[player.Id] = strokes;
        return null;
    }

    public const string InvalidDrawing = "Draw something first, but keep it simple.";

    public static bool IsValidDrawing(List<List<int>> strokes) =>
        strokes.Sum(s => s.Count) is > 0 and <= MaxDrawingPoints && strokes.All(s => s.Count % 2 == 0 && s.All(n => n is >= 0 and <= DrawingSize));

    public static bool IsExpected(Challenge challenge, Player player) =>
        player.Alive && (challenge.Kind != ChallengeKind.DeadAir || player.Id == challenge.OperatorId);

    public static bool HasAnswered(Challenge challenge, Player player) =>
        challenge.Answers.ContainsKey(player.Id) || challenge.Drawings.ContainsKey(player.Id);

    /// <summary>Wrong Picture has no winner, because the drawings are the evidence.</summary>
    public static bool? Score(Challenge challenge, int living) => challenge.Kind switch
    {
        ChallengeKind.WrongPicture => null,
        ChallengeKind.DeadAir => challenge.Answers.Values.Any(a => a[0] == challenge.Code),
        ChallengeKind.Blackout => CorrectAnswers(challenge) * 2 > living,
        _ => TopAnswers(challenge).Count(t => t.Votes >= challenge.Needed) >= 2
    };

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
