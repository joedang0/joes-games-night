namespace TheHaunting.Party;

/// <param name="Id">Also the name of its drawing in wwwroot/overloaded/cargo.js.</param>
/// <param name="Kilos">A typical weight. Pairs are only used when one side is clearly heavier, so it needn't be exact.</param>
public record Thing(string Id, string One, string Many, double Kilos);

public record Pair(string One, int OneCount, string Other, int OtherCount);

public static class Cargo
{
    public static readonly Thing[] Things =
    [
        new("whale", "a blue whale", "blue whales", 140_000),
        new("calf", "a newborn blue whale", "newborn blue whales", 2_700),
        new("heart", "a blue whale's heart", "blue whale hearts", 180),
        new("elephant", "an elephant", "elephants", 6_000),
        new("hippo", "a hippo", "hippos", 1_500),
        new("giraffe", "a giraffe", "giraffes", 1_200),
        new("shark", "a great white shark", "great white sharks", 1_000),
        new("cow", "a dairy cow", "dairy cows", 650),
        new("horse", "a racehorse", "racehorses", 500),
        new("polarbear", "a polar bear", "polar bears", 450),
        new("tortoise", "a giant tortoise", "giant tortoises", 250),
        new("reindeer", "a reindeer", "reindeer", 170),
        new("gorilla", "a gorilla", "gorillas", 160),
        new("ostrich", "an ostrich", "ostriches", 115),
        new("panda", "a giant panda", "giant pandas", 110),
        new("babypanda", "a newborn panda", "newborn pandas", 0.1),
        new("penguin", "an emperor penguin", "emperor penguins", 30),
        new("logan", "Logan the French bulldog", "Logans", 12),
        new("swan", "a swan", "swans", 11),
        new("cat", "a cat", "cats", 4.5),
        new("hedgehog", "a hedgehog", "hedgehogs", 0.8),
        new("robin", "a robin", "robins", 0.018),
        new("trex", "a T. rex", "T. rexes", 7_000),
        new("bus", "a double-decker bus", "double-decker buses", 12_500),
        new("jumbo", "an empty jumbo jet", "empty jumbo jets", 180_000),
        new("taxi", "a London taxi", "London taxis", 2_000),
        new("mini", "a classic Mini", "classic Minis", 620),
        new("tank", "an army tank", "army tanks", 62_500),
        new("train", "the Flying Scotsman", "Flying Scotsmans", 97_500),
        new("shuttle", "an empty Space Shuttle", "empty Space Shuttles", 78_000),
        new("station", "the International Space Station", "space stations", 420_000),
        new("bike", "a bicycle", "bicycles", 12),
        new("bell", "the Big Ben bell", "Big Ben bells", 13_700),
        new("liberty", "the Statue of Liberty", "Statues of Liberty", 204_000),
        new("eiffel", "the Eiffel Tower", "Eiffel Towers", 10_100_000),
        new("angel", "the Angel of the North", "Angels of the North", 208_000),
        new("phonebox", "a red phone box", "red phone boxes", 750),
        new("cloud", "a fluffy white cloud", "fluffy white clouds", 500_000),
        new("pool", "the water in an Olympic pool", "Olympic pools of water", 2_500_000),
        new("moonrock", "all the Moon rock Apollo brought back", "lots of Moon rock", 382),
        new("piano", "a concert grand piano", "concert grand pianos", 480),
        new("washer", "a washing machine", "washing machines", 70),
        new("barrel", "a full keg of beer", "full kegs of beer", 63),
        new("sofa", "a three-seater sofa", "three-seater sofas", 45),
        new("cheese", "a whole wheel of Parmesan", "whole wheels of Parmesan", 38),
        new("potatoes", "a big sack of potatoes", "big sacks of potatoes", 25),
        new("armour", "a suit of armour", "suits of armour", 22),
        new("goldbar", "a gold bar", "gold bars", 12.4),
        new("bowling", "a bowling ball", "bowling balls", 6.5),
        new("cup", "the FA Cup", "FA Cups", 6.3),
        new("turkey", "a Christmas turkey", "Christmas turkeys", 6),
        new("brick", "a house brick", "house bricks", 2.5),
        new("ostrichegg", "an ostrich egg", "ostrich eggs", 1.4),
        new("sugar", "a bag of sugar", "bags of sugar", 1),
        new("pudding", "a big Christmas pudding", "big Christmas puddings", 0.9),
        new("beans", "a tin of beans", "tins of beans", 0.47),
        new("football", "a football", "footballs", 0.43),
        new("mincepie", "a mince pie", "mince pies", 0.06),
        new("egg", "a hen's egg", "hen's eggs", 0.06),
        new("golfball", "a golf ball", "golf balls", 0.046),
        new("coin", "a pound coin", "pound coins", 0.00875)
    ];

    public static readonly Pair[] Pairs =
    [
        new("whale", 1, "bus", 6), new("whale", 1, "elephant", 40), new("whale", 1, "tank", 1), new("whale", 1, "trex", 30), new("whale", 1, "shuttle", 1), new("whale", 2, "jumbo", 1),
        new("whale", 1, "liberty", 1), new("whale", 1, "taxi", 40), new("whale", 1, "cloud", 1), new("whale", 1, "bell", 20),
        new("cloud", 1, "jumbo", 1), new("cloud", 1, "elephant", 150), new("cloud", 1, "bus", 20), new("cloud", 1, "liberty", 1), new("cloud", 1, "train", 8), new("cloud", 1, "pool", 1),
        new("jumbo", 1, "tank", 2), new("jumbo", 1, "bus", 25), new("jumbo", 1, "train", 1), new("jumbo", 1, "elephant", 60), new("jumbo", 1, "mini", 500),
        new("liberty", 1, "train", 1), new("liberty", 1, "elephant", 20), new("angel", 1, "bus", 25), new("angel", 1, "train", 1), new("angel", 1, "shuttle", 1),
        new("station", 1, "jumbo", 1), new("station", 1, "whale", 1), new("station", 1, "liberty", 1), new("station", 1, "bus", 20),
        new("eiffel", 1, "pool", 1), new("eiffel", 1, "jumbo", 100), new("eiffel", 1, "cloud", 40), new("pool", 1, "station", 3), new("pool", 1, "whale", 30),
        new("train", 1, "bus", 5), new("train", 1, "tank", 1), new("train", 1, "elephant", 25), new("shuttle", 1, "bus", 10), new("shuttle", 1, "elephant", 8), new("tank", 1, "trex", 15), new("tank", 1, "bus", 3),
        new("bell", 1, "elephant", 1), new("bell", 1, "taxi", 12), new("bell", 1, "trex", 1), new("bus", 1, "elephant", 1), new("bus", 1, "hippo", 15), new("bus", 1, "mini", 12), new("bus", 1, "cow", 30),
        new("elephant", 1, "taxi", 2), new("elephant", 1, "mini", 15), new("elephant", 1, "calf", 1), new("elephant", 1, "horse", 20), new("elephant", 1, "piano", 8), new("trex", 1, "giraffe", 10), new("trex", 1, "mini", 7),
        new("calf", 1, "hippo", 1), new("calf", 1, "horse", 10), new("calf", 1, "mini", 8), new("calf", 1, "taxi", 2), new("hippo", 1, "mini", 1), new("hippo", 1, "phonebox", 1), new("hippo", 1, "polarbear", 2),
        new("giraffe", 1, "phonebox", 1), new("giraffe", 1, "horse", 1), new("shark", 1, "mini", 1), new("shark", 1, "piano", 1), new("shark", 1, "polarbear", 1), new("taxi", 1, "cow", 5), new("taxi", 1, "hippo", 2),
        new("phonebox", 1, "horse", 1), new("phonebox", 1, "piano", 1), new("phonebox", 1, "washer", 7), new("phonebox", 1, "gorilla", 8), new("mini", 1, "polarbear", 2), new("mini", 1, "tortoise", 1), new("cow", 1, "gorilla", 8), new("cow", 1, "washer", 6),
        new("piano", 1, "gorilla", 1), new("piano", 1, "barrel", 12), new("piano", 1, "tortoise", 1), new("moonrock", 1, "panda", 2), new("moonrock", 1, "tortoise", 1), new("moonrock", 1, "washer", 8), new("moonrock", 1, "mini", 1),
        new("polarbear", 1, "ostrich", 6), new("polarbear", 1, "heart", 1), new("tortoise", 1, "panda", 1), new("tortoise", 1, "washer", 6), new("heart", 1, "ostrich", 1), new("heart", 1, "washer", 1), new("heart", 1, "barrel", 6),
        new("reindeer", 1, "ostrich", 1), new("reindeer", 1, "sofa", 2), new("gorilla", 1, "washer", 1), new("gorilla", 1, "penguin", 8), new("ostrich", 1, "washer", 1), new("ostrich", 1, "sofa", 4), new("panda", 1, "cheese", 2), new("panda", 1, "penguin", 6),
        new("barrel", 1, "sofa", 1), new("barrel", 1, "cheese", 1), new("washer", 1, "potatoes", 5), new("washer", 1, "goldbar", 10), new("cheese", 1, "goldbar", 2), new("cheese", 1, "armour", 1), new("cheese", 1, "potatoes", 1), new("sofa", 1, "goldbar", 5),
        new("armour", 1, "swan", 1), new("armour", 1, "turkey", 6), new("penguin", 1, "swan", 2), new("penguin", 1, "potatoes", 2), new("goldbar", 1, "turkey", 1), new("goldbar", 1, "bowling", 1), new("goldbar", 1, "sugar", 20), new("goldbar", 1, "cup", 1), new("goldbar", 1, "brick", 8),
        new("bike", 1, "cat", 1), new("bike", 1, "turkey", 1), new("swan", 1, "cat", 1), new("swan", 1, "cup", 1), new("cup", 1, "sugar", 4), new("cup", 1, "football", 25), new("cup", 1, "cat", 1), new("turkey", 1, "brick", 1), new("turkey", 1, "pudding", 4),
        new("ostrichegg", 1, "sugar", 1), new("ostrichegg", 1, "egg", 40), new("ostrichegg", 1, "football", 1), new("ostrichegg", 1, "hedgehog", 1), new("babypanda", 1, "egg", 1), new("babypanda", 1, "robin", 10), new("babypanda", 1, "football", 1), new("babypanda", 1, "beans", 1),
        new("hedgehog", 1, "beans", 1), new("hedgehog", 1, "football", 1), new("hedgehog", 1, "robin", 20), new("golfball", 1, "robin", 1), new("golfball", 1, "coin", 8), new("egg", 1, "robin", 2), new("mincepie", 1, "coin", 12), new("pudding", 1, "beans", 1), new("pudding", 1, "mincepie", 25)
    ];

    public static readonly Pair[] LoganPairs =
    [
        new("logan", 1, "cat", 1), new("logan", 1, "turkey", 1), new("logan", 1, "bowling", 1), new("logan", 1, "potatoes", 1), new("logan", 1, "sugar", 6), new("logan", 1, "penguin", 1),
        new("logan", 1, "pudding", 20), new("logan", 1, "football", 50), new("logan", 1, "hedgehog", 5), new("logan", 1, "armour", 1), new("logan", 1, "brick", 8), new("logan", 1, "cup", 1), new("logan", 5, "panda", 1), new("logan", 10, "washer", 1)
    ];

    /// <summary>For the last load: how many of the first balance the second?</summary>
    public static readonly (string Small, string Big)[] Finals =
    [
        ("elephant", "whale"), ("logan", "elephant"), ("logan", "bus"), ("mincepie", "turkey"), ("pudding", "reindeer"), ("bus", "jumbo"), ("cat", "piano"), ("sugar", "washer"), ("egg", "ostrich"), ("hippo", "whale"),
        ("penguin", "polarbear"), ("football", "cow"), ("logan", "horse"), ("beans", "hippo"), ("taxi", "tank"), ("robin", "logan"), ("golfball", "bowling"), ("mini", "train"), ("goldbar", "phonebox"), ("brick", "mini"), ("turkey", "gorilla"), ("elephant", "cloud"), ("whale", "eiffel"), ("babypanda", "panda")
    ];

    private static readonly Dictionary<string, Thing> ById = Things.ToDictionary(t => t.Id);

    public static Thing Find(string id) => ById[id];

    /// <summary>One more thing to hang beside a pair: clearly lighter or heavier than both, but not so much that it's obvious.</summary>
    public static Thing Third(double one, double other, Random random)
    {
        var (light, heavy) = (Math.Min(one, other), Math.Max(one, other));
        var choices = Things.Where(t => t.Kilos >= light / 8 && t.Kilos <= heavy * 8 && Ratio(t.Kilos, light) >= 1.4 && Ratio(t.Kilos, heavy) >= 1.4).ToList();
        return choices[random.Next(choices.Count)];
    }

    private static double Ratio(double one, double other) => Math.Max(one, other) / Math.Min(one, other);

    private static readonly string[] SmallNumbers = ["no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten"];

    public static string Name(Thing thing, int count) => count == 1 ? thing.One : $"{(count < SmallNumbers.Length ? SmallNumbers[count] : count)} {thing.Many}";

    /// <summary>How many balance it, rounded to two figures so it's easy to say.</summary>
    public static int Balance(Thing small, Thing big) => Tidy(big.Kilos / small.Kilos);

    private static int Tidy(double number)
    {
        var step = Math.Pow(10, Math.Max(0, Math.Floor(Math.Log10(number)) - 1));
        return (int)(Math.Round(number / step) * step);
    }

    /// <summary>The right amount with two wrong ones, smallest first. It could be any of the three.</summary>
    public static List<int> Guesses(int right, Random random)
    {
        double[] sizes = random.Next(3) switch { 0 => [1, 4, 15], 1 => [0.25, 1, 4], _ => [0.07, 0.27, 1] };
        return [.. sizes.Select(size => size == 1 ? right : Math.Max(1, Tidy(right * size)))];
    }

    public static string InWords(double kilos) => kilos switch
    {
        >= 1_000 => $"{kilos / 1000:#,0.#} tonne{(kilos == 1000 ? "" : "s")}",
        >= 1 => $"{kilos:0.#} kg",
        _ => $"{kilos * 1000:0} g"
    };
}
