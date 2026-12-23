using System.Text.Json.Serialization;
using System.Text.Json;

namespace TheHaunting.Game;

public class Episode
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Tagline { get; set; } = "";
    /// <summary>What this story calls things. "{guard}" in any line becomes the word for guard, and "{Guard}" starts with a capital.</summary>
    public Dictionary<string, string> Words { get; set; } = [];
    public Speech Speech { get; set; } = new();
    public Twist? Twist { get; set; }
    public List<Character> Cast { get; set; } = [];
    public List<List<string>> Openings { get; set; } = [];
    public List<string> Nights { get; set; } = [];
    public List<string> Ghosts { get; set; } = [];
    public List<string> Deaths { get; set; } = [];
    public List<string> Survivals { get; set; } = [];
    public List<string> BanishedInnocent { get; set; } = [];
    public List<string> BanishedMurderer { get; set; } = [];
    public List<string> BanishedFinale { get; set; } = [];
    public List<List<string>> Finales { get; set; } = [];
    public List<GameEvent> Events { get; set; } = [];
    /// <summary>What the caller says on the phone, by kind of call: tip, bluff, bribe or threat.</summary>
    public Dictionary<string, List<string>> Calls { get; set; } = [];
    public Dictionary<string, List<string>> Endings { get; set; } = [];
}

/// <summary>How the caller sounds. 1 is an ordinary voice, and lower is deeper or slower.</summary>
public class Speech
{
    public double Pitch { get; set; } = 1;
    public double Rate { get; set; } = 1;
}

/// <summary>The extra rule that makes this story play differently.</summary>
public class Twist
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Rule { get; set; } = "";
    /// <summary>What the Sharing Circle asks everyone to write.</summary>
    public List<string> Prompts { get; set; } = [];
}

/// <summary>A title added to the player's own name, such as "Captain" for Captain Joe.</summary>
public class Character
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
}

public class GameEvent
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public string Effect { get; set; } = "";
    public string Rule { get; set; } = "";
}

public class SharedContent
{
    public List<string[]> DrawingPairs { get; set; } = [];
    /// <summary>Two faces that are easy to mix up.</summary>
    public List<string[]> FacePairs { get; set; } = [];
    public List<string> MostLikely { get; set; } = [];
    public List<string> Pictures { get; set; } = [];
    public List<string> Products { get; set; } = [];
    public Dictionary<string, List<string>> LastWinner { get; set; } = [];
    public Tutorial Tutorial { get; set; } = new();
}

public class Tutorial
{
    public List<string> Questions { get; set; } = [];
    public string Death { get; set; } = "";
    /// <summary>One for every phase of the practice round, in order.</summary>
    public List<TutorialStep> Steps { get; set; } = [];
    /// <summary>What the practice round leaves out.</summary>
    public List<string> StillToCome { get; set; } = [];
}

public class TutorialStep
{
    [JsonConverter(typeof(JsonStringEnumConverter<Phase>))]
    public Phase Phase { get; set; }
    public string Tv { get; set; } = "";
    public string Phone { get; set; } = "";
    /// <summary>Shown instead of Phone to anyone who is out of the game.</summary>
    public string? Ghost { get; set; }
    public List<string> Script { get; set; } = [];
}

public class ContentLibrary
{
    public List<Episode> Episodes { get; }
    public SharedContent Shared { get; }

    public ContentLibrary(string folder)
    {
        Episodes = Directory.GetFiles(Path.Combine(folder, "episodes"), "episode.json", SearchOption.AllDirectories)
            .Order()
            .Select(Read<Episode>)
            .ToList();
        Shared = Read<SharedContent>(Path.Combine(folder, "shared", "shared.json"));
    }

    public Episode Episode(string id) => Episodes.First(e => e.Id == id);

    private static T Read<T>(string path) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonSerializerOptions.Web)!;
}
