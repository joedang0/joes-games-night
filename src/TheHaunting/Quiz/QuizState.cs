namespace TheHaunting.Quiz;

public enum QuizPhase { Teams, Intro, Stake, Pick, Question, Reveal, Ready, Describe, TurnOver, Dash, Scores, Winner, PracticeOver }

public enum QuizRound { SplitScreen, NearestWins, DontSayIt, BackYourPartner, Snap, Sabotage, Final }

public enum CardResult { Waiting, Got, Passed, Buzzed }

/// <summary>Everything about the quiz that is saved. The players themselves belong to the lobby.</summary>
public class QuizState
{
    public QuizPhase Phase { get; set; }
    /// <summary>One question of each kind, with no points kept.</summary>
    public bool IsPractice { get; set; }
    public List<Team> Teams { get; set; } = [];
    public int RoundIndex { get; set; }
    /// <summary>Which question of the round, or whose turn it is to describe. Starts at 1.</summary>
    public int Number { get; set; }
    /// <summary>What each team is doing with this question.</summary>
    public List<Turn> Turns { get; set; } = [];
    /// <summary>True once the TV has given the answer away and the points have gone up.</summary>
    public bool IsShown { get; set; }
    /// <summary>What each team won or lost on the last question, by team id.</summary>
    public Dictionary<string, int> Gains { get; set; } = [];
    public string? DescribingTeamId { get; set; }
    public List<Card> Cards { get; set; } = [];
    public List<Dash> Dashes { get; set; } = [];

    /// <summary>Seconds already counted in this step, not including any since RunningSince.</summary>
    public double Elapsed { get; set; }
    /// <summary>Null while paused.</summary>
    public DateTime? RunningSince { get; set; }
    public double? Limit { get; set; }
}

public class Team
{
    public string Id { get; set; } = "";
    public List<string> MemberIds { get; set; } = [];
    public int Score { get; set; }
    public int Colour { get; set; }
}

/// <summary>One team's go at a question.</summary>
public class Turn
{
    public string TeamId { get; set; } = "";
    /// <summary>The one who reads the question, or who bets on their partner.</summary>
    public string LeadId { get; set; } = "";
    public Question? Question { get; set; }
    public NumberQuestion? NumberQuestion { get; set; }
    /// <summary>The order this team sees the answers in, so overhearing "it's the top one" doesn't help anybody else.</summary>
    public List<int> Order { get; set; } = [];
    /// <summary>Answers locked in, by player id, or under the team's own id when one of them answers for both.</summary>
    public Dictionary<string, int> Choices { get; set; } = [];
    public Dictionary<string, long> Guesses { get; set; } = [];
    public double? LockedAt { get; set; }
    public int? Stake { get; set; }
    /// <summary>What the saboteurs can choose from, and what they went for.</summary>
    public List<string> Topics { get; set; } = [];
    public string? Topic { get; set; }
    public string? SaboteurId { get; set; }
}

public class Question
{
    public string Topic { get; set; } = "";
    public string Text { get; set; } = "";
    public List<string> Options { get; set; } = [];
    public int Correct { get; set; }
}

public record NumberQuestion(string Text, long Answer, string Unit = "", bool IsYear = false);

public record WordCard(string Word, string[] Banned);

public record Statement(string Text, bool IsTrue);

public class Card
{
    public string Word { get; set; } = "";
    public List<string> Banned { get; set; } = [];
    public CardResult Result { get; set; }
    public string? BuzzedById { get; set; }
}

/// <summary>One team's run at the final.</summary>
public class Dash
{
    public string TeamId { get; set; } = "";
    public string ActiveId { get; set; } = "";
    public List<Statement> Statements { get; set; } = [];
    public int Position { get; set; }
    public int Streak { get; set; }
    public int Right { get; set; }
    public int Wrong { get; set; }
}
