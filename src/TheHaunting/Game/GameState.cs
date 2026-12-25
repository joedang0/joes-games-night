namespace TheHaunting.Game;

public enum Phase
{
    Lobby, Roles, Opening,
    Sharing, SharingResult,
    Challenge, ChallengeResult, Debate, Vote, VoteReveal, Banished,
    HotSeat, Advert, AdvertVote, AdvertResult,
    Night, Ghosts, Messages, Morning, Footage,
    FinaleIntro, Choice, ChoiceReveal, Credits, Awards,
    TutorialEnd
}

public enum Role { Contestant, Murderer, Guard, Watcher }

public enum Fate { None, Murdered, Banished, Left }

public enum CallKind { Tip, Bluff, Bribe, Threat }

public enum ChallengeKind { WrongPicture, DeadAir, Blackout, MostLikely, PassTheBomb, PrizePot, CastingCall, TenSeconds, CutTheWire }

public class GameState
{
    public string GameId { get; set; } = NewId();
    /// <summary>Which game the host has picked from the main menu.</summary>
    public string? GameChoice { get; set; }
    public Phase Phase { get; set; } = Phase.Lobby;
    public int Round { get; set; }
    public bool IsTutorial { get; set; }
    public string? EpisodeChoice { get; set; }
    /// <summary>Who the host wants as murderers in the next game. Empty leaves it to chance.</summary>
    public List<string> MurdererChoiceIds { get; set; } = [];
    /// <summary>How many the host wants, when they don't mind who.</summary>
    public int? MurdererCountChoice { get; set; }
    public string? EpisodeId { get; set; }
    public List<Player> Players { get; set; } = [];

    public Challenge? Challenge { get; set; }
    public List<Clue> Clues { get; set; } = [];

    public string? VictimId { get; set; }
    public string? DeathText { get; set; }
    public string? GossipPlayerId { get; set; }
    public string? DecoyId { get; set; }
    public int QuietNights { get; set; }
    public bool NewMurdererRecruited { get; set; }

    public List<string> EventIds { get; set; } = [];
    public string? CurrentEventId { get; set; }
    public string? EventPlayerId { get; set; }

    /// <summary>What today's twist did, for everyone to see.</summary>
    public string? TwistNews { get; set; }
    public string? CrownedId { get; set; }
    public string? SharingPrompt { get; set; }
    public List<Share> Shares { get; set; } = [];
    public string? NamedShareId { get; set; }

    public PhoneCall? Call { get; set; }
    public string? CallerProtectsId { get; set; }
    public string? CallerSmearsId { get; set; }
    public List<Footage> Footage { get; set; } = [];
    public Advert? Advert { get; set; }
    public LieTest? LieTest { get; set; }
    public List<Award> Awards { get; set; } = [];

    /// <summary>Every vote cast tonight, kept for the caller's deals and the awards.</summary>
    public List<Ballot> Ballots { get; set; } = [];
    public List<CastVote> RevealOrder { get; set; } = [];
    /// <summary>How many reveals happen by themselves before the host must trigger the next.</summary>
    public int HoldAt { get; set; }
    public int RevealCount { get; set; }
    public bool HideVoters { get; set; }
    public List<string> TiedIds { get; set; } = [];
    public bool IsRevote { get; set; }
    public string? BanishedId { get; set; }
    public string? TieBreak { get; set; }

    public bool IsFinale { get; set; }
    public List<FinalChoice> Choices { get; set; } = [];

    public Role? Winner { get; set; }
    public string? EndingText { get; set; }
    public List<string> Script { get; set; } = [];
    public List<string> Used { get; set; } = [];

    public DateTime? TimerEndsAt { get; set; }
    public double? PausedSeconds { get; set; }

    public static string NewId() => Guid.NewGuid().ToString("N")[..12];
}

public class Player
{
    public string Id { get; set; } = GameState.NewId();
    public string Token { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    /// <summary>Made up to fill a seat in a practice. Never in a real game.</summary>
    public bool IsPretend { get; set; }
    public int PhotoVersion { get; set; }
    public bool RetakeRequested { get; set; }
    /// <summary>Their phone shows bigger text and fewer extras.</summary>
    public bool IsSimple { get; set; }

    public string? CharacterId { get; set; }
    public Role Role { get; set; }
    public bool Ready { get; set; }
    public bool Alive { get; set; } = true;
    public Fate Fate { get; set; }
    /// <summary>False for anyone banished in the finale, whose role stays secret until the credits.</summary>
    public bool RoleIsPublic { get; set; }
    public List<Note> Notes { get; set; } = [];

    public NightChoice? Night { get; set; }
    public string? LastProtectedId { get; set; }
    public string? VoteId { get; set; }
    public bool? WantsToEnd { get; set; }

    public string? Fragment { get; set; }
    public GhostMessage? Message { get; set; }

    /// <summary>Drawn by everyone still alive each night, but only shown if they turn out to be the victim.</summary>
    public List<List<int>>? LastWords { get; set; }
    public string? AdvertVoteId { get; set; }
    public int CallsReceived { get; set; }
    public int CrownsWorn { get; set; }
    public int Cabin { get; set; }
}

public record Note(int Round, string Text);

public record NightChoice(string? TargetId);

public record GhostMessage(string TargetId, bool Trust);

public record CastVote(string VoterId, string TargetId);

public record Ballot(int Round, string VoterId, string TargetId, bool IsRevote);

/// <summary>Something written in the Sharing Circle. Who wrote it stays secret unless it is the one that gets named.</summary>
public record Share(string Id, string PlayerId, string Text);

public record Footage(int Round, List<string> PlayerIds);

public record Award(string Title, string PlayerId, string Reason);

public record LieQuestion(string Text, bool Truth);

public class PhoneCall
{
    public int Round { get; set; }
    public string PlayerId { get; set; } = "";
    public CallKind Kind { get; set; }
    public string TargetId { get; set; } = "";
    public string Text { get; set; } = "";
    public bool Answered { get; set; }
    public bool Finished { get; set; }
}

public class Advert
{
    public List<string> PlayerIds { get; set; } = [];
    public string Product { get; set; } = "";
    public string? WinnerId { get; set; }
}

public class LieTest
{
    public string PlayerId { get; set; } = "";
    public List<LieQuestion> Questions { get; set; } = [];
    public List<bool> Answers { get; set; } = [];
    public bool Revealed { get; set; }
    public double DebateSecondsLeft { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public int Lies => Questions.Zip(Answers).Count(pair => pair.First.Truth != pair.Second);
}

public record FinalChoice(string PlayerId, bool End);

/// <param name="Proven">True for clues won in a challenge. Ghost messages may be lies.</param>
public record Clue(int Round, string Text, bool Proven, string? AuthorId, bool Honest);

public class Challenge
{
    public ChallengeKind Kind { get; set; }
    public bool? Won { get; set; }

    /// <summary>Drawing prompts, code digits or hints: what each phone is shown.</summary>
    public Dictionary<string, string> Private { get; set; } = [];
    public Dictionary<string, List<string>> Answers { get; set; } = [];

    public Dictionary<string, List<List<int>>> Drawings { get; set; } = [];

    public string Code { get; set; } = "";
    public string? OperatorId { get; set; }

    public List<string> Before { get; set; } = [];
    public List<string> After { get; set; } = [];
    public int ChangedBox { get; set; }

    public List<string> Questions { get; set; } = [];
    /// <summary>How many must agree, or the pounds needed in the prize pot.</summary>
    public int Needed { get; set; }

    /// <summary>Set when the host lights the fuse or starts the clock.</summary>
    public DateTime? StartedAt { get; set; }

    public string? HolderId { get; set; }
    public DateTime HeldSince { get; set; }
    public List<BombPass> Passes { get; set; } = [];
    public bool BombIsFinished { get; set; }

    /// <summary>When each player's audition photo was taken. The photos themselves are files.</summary>
    public Dictionary<string, long> Auditions { get; set; } = [];

    public int SafeWire { get; set; }
}

/// <param name="Jumped">True when the last holder kept it too long and it moved by itself.</param>
public record BombPass(string PlayerId, bool Jumped);
