namespace TheHaunting.Derby;

/// <param name="Kind">The shape of the road, which the TV turns into bends, loops, jumps and so on.</param>
/// <param name="Speed">How fast everybody goes here, compared with a flat straight.</param>
public record Section(string Kind, string Name, double Length, double Speed = 1);

/// <param name="Middle">Shuffled for every race, so the same track never runs quite the same way twice.</param>
public record Track(string Id, string Name, string Tagline, Section[] Start, Section[] Middle, Section[] Finish);

public record Mount(string Id, string Name);

public record Choice(string Id, string Name);

/// <summary>Everything a race can be made of.</summary>
public static class Stable
{
    public static readonly Track[] Tracks =
    [
        new("pier", "Seaside Pier", "Up the helter-skelter, round the loop, and try not to end up in the sea.",
            [new("straight", "The prom", 110), new("climb", "Up to the pier", 90, 0.85)],
            [new("loop", "Loop the loop", 120, 1.2), new("hazard", "Beach ball alley", 150), new("helix", "The helter-skelter", 230, 1.05), new("bends", "The boardwalk", 190), new("jump", "Shark gap", 110, 1.15)],
            [new("drop", "The log flume", 130, 1.35), new("straight", "The sands", 120)]),
        new("carpark", "Multi-Storey Mayhem", "Round and round the car park, then straight off the roof.",
            [new("hazard", "The trolley park", 140), new("helix", "The ramps", 230, 0.95)],
            [new("zigzag", "Level four", 270), new("hazard", "Reversing cars", 140), new("fork", "The staff exit", 190)],
            [new("jump", "Off the roof", 130, 1.2), new("drop", "The service road", 130, 1.3), new("straight", "The ring road", 130)]),
        new("alps", "Alpine Plunge", "It's downhill all the way, and nobody has brakes.",
            [new("straight", "The summit", 90), new("drop", "The black run", 150, 1.35)],
            [new("pipe", "The bobsleigh run", 220, 1.25), new("hazard", "Avalanche corner", 150), new("zigzag", "The slalom", 260), new("fork", "Off piste", 190, 1.05)],
            [new("jump", "The ski jump", 140, 1.3), new("drop", "The nursery slope", 110, 1.15), new("straight", "The village", 110)]),
        new("volcano", "Mount Custard", "An active volcano. It isn't lava, but it is very hot.",
            [new("straight", "Base camp", 100), new("bends", "The foothills", 180)],
            [new("bridge", "The rope bridge", 160, 0.95), new("hazard", "Falling rocks", 150), new("pipe", "The custard tubes", 210, 1.15), new("jump", "The crater", 130, 1.15), new("bumps", "The hot springs", 140)],
            [new("loop", "The eruption", 130, 1.2), new("straight", "The pudding fields", 130)]),
        new("kitchen", "Giant's Kitchen", "Everybody has been shrunk. Please don't wake the cat.",
            [new("straight", "The worktop", 110), new("bends", "Round the mugs", 180)],
            [new("loop", "The toy track", 130, 1.25), new("jump", "Toaster launch", 120, 1.2), new("hazard", "Fruit fall", 150), new("bumps", "The biscuits", 150), new("fork", "Behind the bread bin", 190)],
            [new("bridge", "The ruler", 150), new("straight", "The chopping board", 130)]),
        new("moon", "Moon Base Nine", "Very little gravity, and even less health and safety.",
            [new("straight", "Launch pad", 100), new("bumps", "The craters", 170)],
            [new("jump", "Small step", 150, 1.1), new("hazard", "Meteor shower", 160), new("loop", "The space ring", 140, 1.2), new("helix", "The gravity well", 230, 1.1), new("jump", "Giant leap", 170, 1.15)],
            [new("bends", "Alien country", 180), new("straight", "Mission control", 120)]),
        new("haunted", "Dreadful Hall", "Nobody has lived here for a hundred years. Several people have died here since Tuesday.",
            [new("straight", "The graveyard", 110), new("climb", "The front steps", 90, 0.85)],
            [new("helix", "The spiral staircase", 230, 1.05), new("hazard", "The ballroom", 150), new("bends", "The west wing", 190), new("jump", "The missing floor", 120, 1.15), new("zigzag", "The secret passage", 240)],
            [new("drop", "The laundry chute", 130, 1.3), new("straight", "The crypt", 120)]),
        new("splash", "Splash City", "Please don't run, dive, bomb, or bring a llama into the pool.",
            [new("straight", "The changing rooms", 100), new("climb", "The queue", 90, 0.85)],
            [new("corkscrew", "The Corkscrew", 180, 1.2), new("hazard", "Duck crossing", 150), new("helix", "The plughole", 230, 1.1), new("bumps", "The wave machine", 150), new("pipe", "The tube slide", 210, 1.2)],
            [new("drop", "The big slide", 140, 1.35), new("straight", "The paddling pool", 110)]),
        new("market", "Bargain Bonanza", "Everything must go. Mostly over the edge.",
            [new("straight", "The entrance", 100), new("bends", "Fruit and veg", 180)],
            [new("hazard", "The cheese counter", 150), new("zigzag", "The aisles", 260), new("jump", "Freezer leap", 120, 1.15), new("fork", "Baskets only", 190), new("bumps", "The egg boxes", 140)],
            [new("bridge", "The conveyor belt", 150, 1.1), new("loop", "The special offer", 130, 1.2), new("straight", "The checkout", 120)]),
        new("body", "Swallowed!", "The giant came back to the kitchen, and it was hungry.",
            [new("straight", "The tongue", 90), new("drop", "Down the hatch", 130, 1.3)],
            [new("corkscrew", "The guts", 190, 1.15), new("hazard", "Germ alley", 150), new("jump", "Stomach leap", 120, 1.15), new("bridge", "The ribs", 170), new("helix", "The inner ear", 230, 1.05)],
            [new("pipe", "Up the nose", 190, 1.1), new("jump", "The sneeze", 130, 1.4), new("straight", "The hanky", 120)])
    ];

    public static readonly Mount[] Mounts =
    [
        new("sofa", "a sofa"), new("trolley", "a shopping trolley"), new("bathtub", "a bathtub"), new("chair", "an office chair"), new("mower", "a lawnmower"),
        new("ostrich", "an ostrich"), new("snail", "a giant snail"), new("llama", "a llama"), new("pig", "a pig"), new("panto", "a pantomime horse")
    ];

    /// <summary>What everybody can wear on their head.</summary>
    public static readonly Choice[] Hats =
    [
        new("cap", "Riding cap"), new("top", "Top hat"), new("crown", "Crown"), new("party", "Party hat"), new("cone", "Traffic cone"), new("viking", "Viking helmet"),
        new("cowboy", "Cowboy hat"), new("chef", "Chef's hat"), new("propeller", "Propeller cap"), new("plant", "Plant pot"), new("duck", "Rubber duck"), new("pan", "Saucepan")
    ];

    /// <summary>What they do on the podium, whether or not anyone wants to see it.</summary>
    public static readonly Choice[] Dances =
    [
        new("hop", "The Bounce"), new("spin", "The Spin"), new("worm", "The Worm"), new("flip", "The Somersault"), new("robot", "The Robot"), new("moonwalk", "The Moonwalk")
    ];

    /// <summary>Riders the house lends out, so a small family still gets a proper field.</summary>
    public static readonly string[] HouseRiders = ["Honest Barry", "Big Sheila", "The Vicar", "Cousin Nigel", "Nan's Mate Pat", "The Plumber"];

    /// <summary>Things that happen to one unlucky, or lucky, rider in the middle of a race. The gag is different on every track.</summary>
    public static readonly string[] Surprises = ["rocket", "banana", "ufo", "gag"];

    public static Track TrackOf(string id) => Tracks.First(t => t.Id == id);

    public static Mount MountOf(string id) => Mounts.First(m => m.Id == id);
}
