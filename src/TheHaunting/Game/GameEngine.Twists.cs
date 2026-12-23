using System.Text.RegularExpressions;

namespace TheHaunting.Game;

/// <summary>The one rule that each story adds to the usual game.</summary>
public partial class GameEngine
{
    private const string Crown = "crown";
    private const string Cabins = "cabins";
    private const string Circle = "circle";
    private const int LongestShare = 120;
    private static readonly int[] SharingRounds = [2, 3];

    public static readonly string[] Twists = [Crown, Cabins, Circle];

    public Twist? Twist => State.IsTutorial || State.EpisodeId == null ? null : Episode.Twist;

    private void BeginTwist(List<string> script)
    {
        if (Twist == null)
        {
            return;
        }
        script.Add(Twist.Rule);
        if (Twist.Id == Cabins)
        {
            AssignCabins(script);
        }
        else if (Twist.Id == Crown)
        {
            PassTheCrown(script);
        }
    }

    // ---------- The crown ----------

    /// <summary>Goes to somebody new each day until everyone has had a turn.</summary>
    private void PassTheCrown(List<string> script)
    {
        var fewest = Living.Min(p => p.CrownsWorn);
        var wearer = Pick(Living.Where(p => p.CrownsWorn == fewest));
        wearer.CrownsWorn++;
        State.CrownedId = wearer.Id;
        State.TwistNews = $"{wearer.Name} wears the crown today, so their vote counts twice.";
        script.Add(State.TwistNews);
    }

    // ---------- Cabin mates ----------

    /// <summary>Pairs everyone up. With an odd number, the last cabin sleeps three.</summary>
    private void AssignCabins(List<string> script)
    {
        var shuffled = Shuffle(State.Players);
        for (var i = 0; i < shuffled.Count; i++)
        {
            shuffled[i].Cabin = Math.Min(i / 2, shuffled.Count / 2 - 1) + 1;
        }
        script.AddRange(shuffled.GroupBy(p => p.Cabin).Select(g => $"Cabin {g.Key}: {JoinNames(g.Select(p => p.Name))}."));
    }

    private void SearchCabin(Player victim, List<string> script)
    {
        var mates = Living.Where(p => p.Cabin == victim.Cabin).ToList();
        if (Twist?.Id != Cabins || mates.Count == 0)
        {
            return;
        }
        foreach (var mate in mates)
        {
            AddNote(mate, mate.Role == Role.Murderer
                ? $"You searched the cabin first and destroyed what {victim.Name} left behind. Make something up."
                : $"{victim.Name} left you a note, and it's true: {TrueClue(mate)}");
        }
        State.TwistNews = $"{JoinNames(mates.Select(p => p.Name))} shared a cabin with {victim.Name}, and found something there.";
        script.Add(State.TwistNews);
        script.Add("It's in your secret notes. Tell everyone the truth, a lie or nothing at all.");
    }

    public string? BadgeOf(Player player) => Twist?.Id switch
    {
        Cabins when player.Cabin > 0 => $"Cabin {player.Cabin}",
        Crown when player.Id == State.CrownedId => "Crown",
        _ => null
    };

    // ---------- The sharing circle ----------

    private void BeginDay()
    {
        if (Twist?.Id != Circle || !SharingRounds.Contains(State.Round))
        {
            BeginChallenge();
            return;
        }
        State.Shares = [];
        State.NamedShareId = null;
        State.SharingPrompt = history.Pick(Twist.Prompts, p => EpisodeKey("share", p), State.Used, random);
        Enter(Phase.Sharing, 90,
            "Please take a seat in the Sharing Circle, and pick up your phone.",
            State.SharingPrompt,
            "It's anonymous. Mostly. Once we've read them all out, {caller} will name whoever wrote one of them.");
    }

    public string? SubmitShare(Player player, string text)
    {
        if (State.Phase != Phase.Sharing || !player.Alive)
        {
            return "The circle is closed.";
        }
        text = Regex.Replace(text ?? "", @"\s+", " ").Trim();
        if (text.Length is 0 or > LongestShare)
        {
            return $"Write something, up to {LongestShare} letters.";
        }
        State.Shares.RemoveAll(s => s.PlayerId == player.Id);
        State.Shares.Add(new Share(GameState.NewId(), player.Id, text));
        return null;
    }

    /// <summary>Lets the host take down something that went too far.</summary>
    public void RemoveShare(string shareId)
    {
        State.Shares.RemoveAll(s => s.Id == shareId);
        if (State.NamedShareId == shareId)
        {
            State.TwistNews = null;
            State.Script = ["That one has been taken down. On with the day."];
        }
    }

    private void BeginSharingResult()
    {
        if (State.Shares.Count == 0)
        {
            BeginChallenge();
            return;
        }
        State.Shares = Shuffle(State.Shares);
        Enter(Phase.SharingResult, null,
            "Thank you all for being so brave. Read each one out, in your calmest voice.",
            "Let everyone guess who wrote what. Then press the button, and one of them will be named.");
    }

    private void ContinueSharing()
    {
        if (State.NamedShareId != null || State.Shares.Count == 0)
        {
            BeginChallenge();
            return;
        }
        var named = Pick(State.Shares);
        State.NamedShareId = named.Id;
        State.TwistNews = $"{Find(named.PlayerId)!.Name} wrote \"{named.Text}\"";
        State.Script = [Say("{caller} has chosen."), State.TwistNews, "Would you like to explain yourself?"];
    }
}
