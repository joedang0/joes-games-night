namespace TheHaunting.Museum;

public enum MuseumPhase { Welcome, Writing, Perform, Sketch, Duel, Guess, Reveal, Scores, Heist, HeistReveal, Statues, Finish, PracticeOver, Value, Paint, Describe, Repaint, Unveil, WorstVote, Worst }

/// <summary>Everything about the museum that is saved. The players themselves belong to the lobby.</summary>
public class MuseumState
{
    public MuseumPhase Phase { get; set; }
    /// <summary>A few quick exhibits to show how it works, with no points kept.</summary>
    public bool IsPractice { get; set; }
    /// <summary>1 is true things, 2 is what-ifs and drawings for double points.</summary>
    public int Half { get; set; } = 1;
    /// <summary>Both halves, in the order they're shown.</summary>
    public List<Exhibit> Exhibits { get; set; } = [];
    public string? CurrentId { get; set; }
    /// <summary>How many answers or robberies have been revealed, or which statue the tour has got to.</summary>
    public int Shown { get; set; }
    /// <summary>Who each thief has decided to rob, by thief id.</summary>
    public Dictionary<string, string> Targets { get; set; } = [];
    /// <summary>How the robberies went, in the order the TV shows them. Empty until the lights come back on.</summary>
    public List<Robbery> Robberies { get; set; } = [];
    public List<Restoration> Restorations { get; set; } = [];
    /// <summary>Which restoration the TV has got to.</summary>
    public int RestorationIndex { get; set; }
    /// <summary>Which one each player thinks is the worst.</summary>
    public Dictionary<string, string> WorstVotes { get; set; } = [];
    public bool IsRestorationJudged { get; set; }
    public List<Statue> Statues { get; set; } = [];
    public List<Prize> Prizes { get; set; } = [];
    /// <summary>Everyone who has written or drawn something, by id, so they still get the credit if they leave.</summary>
    public Dictionary<string, string> Names { get; set; } = [];

    /// <summary>Seconds already counted in this step, not including any since RunningSince.</summary>
    public double Elapsed { get; set; }
    /// <summary>Null while paused.</summary>
    public DateTime? RunningSince { get; set; }
    public double? Limit { get; set; }
}

/// <summary>One question about one player: their real answer, and everybody's fakes.</summary>
public class Exhibit
{
    public string Id { get; set; } = "";
    public string PlayerId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Half { get; set; }
    public string ToThem { get; set; } = "";
    public string Text { get; set; } = "";
    public bool IsDrawing { get; set; }
    /// <summary>A real answer with no name on it. Its Answers are the people it could be.</summary>
    public bool IsMystery { get; set; }
    /// <summary>Everybody draws the same person, live, and one of the drawings is a self-portrait.</summary>
    public bool IsForgery { get; set; }
    /// <summary>The answer is a number, and the nearest guess wins.</summary>
    public bool IsValuation { get; set; }
    /// <summary>In a valuation, the real number from the star and everyone else's guess.</summary>
    public Dictionary<string, int> Amounts { get; set; } = [];
    /// <summary>The other half of a double act. Null for everything else.</summary>
    public string? PartnerId { get; set; }
    public string? PartnerName { get; set; }
    /// <summary>In a double act, who each of the pair chose. From everyone else, whether they'd match.</summary>
    public Dictionary<string, string> Choices { get; set; } = [];
    public List<string> Stock { get; set; } = [];
    public List<string> Fakers { get; set; } = [];
    /// <summary>What's been handed in so far, by player id.</summary>
    public Dictionary<string, Answer> Drafts { get; set; } = [];
    /// <summary>What goes on the wall. Empty until everyone has finished writing.</summary>
    public List<Answer> Answers { get; set; } = [];
    /// <summary>Answer ids, by the player who picked them.</summary>
    public Dictionary<string, string> Guesses { get; set; } = [];
    /// <summary>The order the TV gives them away. The real one is always last.</summary>
    public List<string> RevealOrder { get; set; } = [];
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsSpecial => IsForgery || IsValuation || PartnerId != null;
    /// <summary>True when it's a matter of picking the real one from a set of answers.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasAnswers => !IsValuation && PartnerId == null;
    public bool IsFinished { get; set; }
    public bool IsSkipped { get; set; }
}

public class Answer
{
    public string Id { get; set; } = "";
    public bool IsTrue { get; set; }
    /// <summary>Who this stands for, in a mystery exhibit.</summary>
    public string? SuspectId { get; set; }
    /// <summary>Empty when the museum made it up.</summary>
    public List<string> AuthorIds { get; set; } = [];
    /// <summary>On the real answer, anyone whose fake turned out to say the same thing.</summary>
    public List<string> MatchedByIds { get; set; } = [];
    public string? Text { get; set; }
    public List<List<int>>? Strokes { get; set; }
}

/// <summary>One painting, and what two other people did to it.</summary>
public class Restoration
{
    public string Id { get; set; } = "";
    public string PlayerId { get; set; } = "";
    public string Name { get; set; } = "";
    public string ToThem { get; set; } = "";
    public string Text { get; set; } = "";
    public Answer? Original { get; set; }
    public string? DescriberId { get; set; }
    public Answer? Description { get; set; }
    public string? RepainterId { get; set; }
    public Answer? Repainted { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public IEnumerable<Answer> Pieces => new[] { Original, Description, Repainted }.OfType<Answer>();
}

/// <param name="Amount">Nothing if more than one of them turned up.</param>
public record Robbery(string TargetId, List<string> ThiefIds, int Amount);

public record Fact(string Question, string? Text, List<List<int>>? Strokes);

public record Statue(string PlayerId, string Name, string Note, List<Fact> Facts);

public record Prize(string PlayerId, string Title, string Why);
