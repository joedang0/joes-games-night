namespace TheHaunting.Party;

/// <param name="Picture">Which paper scene pops up. They're drawn in wwwroot/bingo/pictures.js.</param>
public record BingoCall(int Number, string Picture, string[] Rhymes);

public static class BingoCalls
{
    public static readonly BingoCall[] All =
    [
        new(1, "sun", ["Out in the sun", "Having some fun"]),
        new(2, "shoe", ["I've lost a shoe", "Something's stuck to my shoe"]),
        new(3, "tea", ["Cup of tea", "Put the kettle on for me"]),
        new(4, "door", ["Who's that at the door", "Don't answer the door"]),
        new(5, "bee", ["Bees in the hive", "I've annoyed the whole hive"]),
        new(6, "bricks", ["A big pile of bricks", "The builder's playing tricks"]),
        new(7, "cloud", ["Up in heaven", "One cloud over Devon"]),
        new(8, "cake", ["Cake on a plate", "Who ate it? It was on that plate"]),
        new(9, "wine", ["A nice glass of wine", "That one's mine"]),
        new(10, "hen", ["A big fat hen", "She's laid another one again"]),
        new(11, "legs", ["Lovely legs", "Pins like tent pegs"]),
        new(12, "elf", ["The elf's off the shelf", "I saw it myself"]),
        new(13, "cat", ["Unlucky for some", "Black cat, here I come"]),
        new(14, "heart", ["Valentine's Day", "Love's on the way"]),
        new(15, "rugby", ["The whole rugby team", "Mud on the whole team"]),
        new(16, "lolly", ["Never been kissed", "Sweets I couldn't resist"]),
        new(17, "disco", ["The dancing queen", "Best disco I've seen"]),
        new(18, "candles", ["Old enough to know better", "Grown up, more or less"]),
        new(19, "guitar", ["Goodbye, teens", "Blue suede shoes and tight jeans"]),
        new(20, "darts", ["One score, and plenty", "The bit of the dartboard that's always empty"]),
        new(21, "key", ["The key of the door", "Locked out once more"]),
        new(22, "ducks", ["Two little ducks", "Quack, quack"]),
        new(23, "sheep", ["Can't sleep", "Count another sheep"]),
        new(24, "stocking", ["Christmas Eve", "One more present up my sleeve"]),
        new(25, "pudding", ["Christmas Day", "Set fire to the pudding, then run away"])
    ];

    public static readonly string[] Prizes =
    [
        "a slightly used trombone", "half a canoe", "a year's supply of string", "a portrait of somebody else's nan", "one roller skate", "a signed photograph of a potato",
        "a grandfather clock with no hands", "the world's second largest spoon", "a jigsaw of plain sky", "a ladder with one rung", "a tin with no label", "a parrot that only says sorry",
        "a chocolate teapot, already melting", "a weekend for two in a lay-by", "an inflatable dartboard", "a hat for a horse", "eleven odd socks", "a statue of a different dog",
        "an umbrella for indoor use only", "a waterproof teabag", "a map of a town that's closed", "a bucket of left-handed screws", "a full set of one cup", "Logan's second favourite stick"
    ];
}
