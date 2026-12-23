namespace TheHaunting.Quiz;

/// <summary>For the round where the nearest guess wins, so every answer is a whole number.</summary>
public static class QuizNumbers
{
    public static readonly NumberQuestion[] All =
    [
        new("How many steps are there to the very top of the Eiffel Tower?", 1665, "steps"),
        new("In what year did the first iPhone go on sale?", 2007, IsYear: true),
        new("How many minutes are there in a week?", 10080, "minutes"),
        new("In what year was the first Harry Potter book published?", 1997, IsYear: true),
        new("How tall is Big Ben's tower, in metres?", 96, "metres"),
        new("How many Earth days does Mercury take to go round the sun?", 88, "days"),
        new("How high is Mount Everest, in metres?", 8849, "metres"),
        new("How many countries are members of the United Nations?", 193, "countries"),
        new("Counting every size, how many squares are on a chessboard?", 204, "squares"),
        new("How many seconds are there in a day?", 86400, "seconds"),
        new("How many years did the Hundred Years' War last?", 116, "years"),
        new("In what year did somebody first walk on the moon?", 1969, IsYear: true),
        new("How many spots are there on a pair of dice?", 42, "spots"),
        new("How many spots are there on a full set of double-six dominoes?", 168, "spots"),
        new("How many tiles are in a normal game of Scrabble?", 100, "tiles"),
        new("How many balls are on the table when a snooker match starts?", 22, "balls"),
        new("How tall is the London Eye, in metres?", 135, "metres"),
        new("How many steps are there to the top of the dome of St Paul's?", 528, "steps"),
        new("How many floors does the Empire State Building have?", 102, "floors"),
        new("In what year did the Channel Tunnel open?", 1994, IsYear: true),
        new("In what year was the first Eurovision Song Contest?", 1956, IsYear: true),
        new("How long is Hadrian's Wall, in miles?", 73, "miles"),
        new("How long is the River Thames, in miles?", 215, "miles"),
        new("How many episodes of Fawlty Towers were made?", 12, "episodes"),
        new("How many episodes of Friends were made?", 236, "episodes"),
        new("How many elements are in the periodic table?", 118, "elements"),
        new("How many teeth does a grown-up dog have?", 42, "teeth"),
        new("How many legs do ten spiders and ten ants have altogether?", 140, "legs"),
        new("How many letters are in the full name of the Welsh village that starts Llanfairpwll?", 58, "letters"),
        new("How many old pence were there in a pound?", 240, "pence"),
        new("How many presents are there altogether in The Twelve Days of Christmas?", 364, "presents"),
        new("For how many years was Elizabeth II queen?", 70, "years"),
        new("How many miles to John o'Groats does the signpost at Land's End say?", 874, "miles"),
        new("In what year was the first Christmas card sold?", 1843, IsYear: true),
        new("How many spaces are there round a Monopoly board?", 40, "spaces"),
        new("How many hours are there in a normal year?", 8760, "hours"),
        new("In what year did the London Underground open?", 1863, IsYear: true),
        new("How many feet are there in a mile?", 5280, "feet"),
        new("How old was the oldest person ever recorded?", 122, "years"),
        new("How many keys are on a full-size piano?", 88, "keys")
    ];
}

public static class QuizWords
{
    public static readonly WordCard[] All =
    [
        new("Snowman", ["Carrot", "Winter", "Build", "Cold"]), new("Teapot", ["Drink", "Pour", "Hot", "Spout"]), new("Penguin", ["Bird", "Ice", "Black", "Waddle"]),
        new("Birthday", ["Cake", "Present", "Year", "Candles"]), new("Umbrella", ["Rain", "Wet", "Open", "Handle"]), new("Pirate", ["Ship", "Treasure", "Eye patch", "Parrot"]),
        new("Hairdresser", ["Cut", "Scissors", "Barber", "Salon"]), new("Vampire", ["Blood", "Bat", "Dracula", "Teeth"]), new("Lighthouse", ["Sea", "Ship", "Rocks", "Tower"]),
        new("Toothbrush", ["Clean", "Mouth", "Paste", "Bathroom"]), new("Camping", ["Tent", "Outdoors", "Sleeping bag", "Holiday"]), new("Spaghetti", ["Pasta", "Italian", "Long", "Bolognese"]),
        new("Wedding", ["Bride", "Groom", "Married", "Church"]), new("Moustache", ["Face", "Lip", "Hair", "Shave"]), new("Elephant", ["Trunk", "Big", "Grey", "Tusks"]),
        new("Library", ["Books", "Quiet", "Borrow", "Read"]), new("Volcano", ["Lava", "Mountain", "Erupt", "Hot"]), new("Astronaut", ["Space", "Moon", "Rocket", "Helmet"]),
        new("Sandcastle", ["Beach", "Bucket", "Spade", "Build"]), new("Dentist", ["Teeth", "Drill", "Filling", "Chair"]), new("Pancake", ["Flip", "Batter", "Pan", "Lemon"]),
        new("Scarecrow", ["Field", "Birds", "Straw", "Farmer"]), new("Hiccups", ["Water", "Breath", "Noise", "Fright"]), new("Sausage", ["Meat", "Barbecue", "Pork", "Mash"]),
        new("Roller coaster", ["Ride", "Theme park", "Loop", "Scream"]), new("Sunburn", ["Red", "Skin", "Cream", "Hot"]), new("Traffic jam", ["Cars", "Road", "Stuck", "Motorway"]),
        new("Detective", ["Clue", "Crime", "Sherlock", "Police"]), new("Alarm clock", ["Morning", "Wake", "Time", "Ring"]), new("Trampoline", ["Bounce", "Jump", "Garden", "Spring"]),
        new("Gravy", ["Roast", "Pour", "Brown", "Sauce"]), new("Ghost", ["Haunted", "Boo", "Sheet", "Dead"]), new("Karaoke", ["Sing", "Words", "Microphone", "Song"]),
        new("Mermaid", ["Tail", "Fish", "Sea", "Ariel"]), new("Remote control", ["Television", "Buttons", "Batteries", "Channel"]), new("Hedgehog", ["Spikes", "Garden", "Ball", "Prickly"]),
        new("Postman", ["Letters", "Pat", "Deliver", "Van"]), new("Rainbow", ["Colours", "Sky", "Sun", "Gold"]), new("Jigsaw", ["Puzzle", "Pieces", "Picture", "Box"]),
        new("Superhero", ["Cape", "Batman", "Powers", "Save"]), new("Tractor", ["Farm", "Field", "Wheels", "Drive"]), new("Bagpipes", ["Scotland", "Kilt", "Blow", "Music"]),
        new("Treadmill", ["Run", "Gym", "Machine", "Exercise"]), new("Custard", ["Yellow", "Pudding", "Crumble", "Pour"]), new("Wizard", ["Magic", "Wand", "Harry Potter", "Spell"]),
        new("Passport", ["Holiday", "Airport", "Photo", "Travel"]), new("Snoring", ["Sleep", "Loud", "Nose", "Night"]), new("Goldfish", ["Bowl", "Pet", "Orange", "Swim"]),
        new("Escalator", ["Stairs", "Moving", "Shop", "Up"]), new("Popcorn", ["Cinema", "Film", "Sweet", "Salty"]), new("Mosquito", ["Bite", "Itch", "Insect", "Buzz"]),
        new("Crossword", ["Clue", "Puzzle", "Newspaper", "Letters"]), new("Flamingo", ["Pink", "Bird", "Leg", "Stand"]), new("Chimney", ["Smoke", "Santa", "Roof", "Fire"]),
        new("Wheelbarrow", ["Garden", "Push", "Soil", "Carry"]), new("Dinosaur", ["Extinct", "Jurassic", "T. rex", "Fossil"]), new("Marmite", ["Toast", "Love", "Hate", "Spread"]),
        new("Hammock", ["Swing", "Trees", "Lie", "Relax"]), new("Magnet", ["Fridge", "Metal", "Stick", "Attract"]), new("Pyjamas", ["Bed", "Night", "Wear", "Sleep"]),
        new("Kangaroo", ["Australia", "Pouch", "Hop", "Joey"]), new("Bonfire", ["Guy", "November", "Burn", "Wood"]), new("Submarine", ["Underwater", "Yellow", "Sea", "Periscope"]),
        new("Knitting", ["Wool", "Needles", "Jumper", "Granny"]), new("Queue", ["Line", "Wait", "British", "Shop"]), new("Fortune teller", ["Crystal ball", "Future", "Predict", "Palm"]),
        new("Magician", ["Rabbit", "Hat", "Trick", "Wand"]), new("Satnav", ["Car", "Directions", "Turn", "Map"]), new("Cheese", ["Milk", "Mouse", "Cheddar", "Cracker"]),
        new("Seagull", ["Chips", "Bird", "Beach", "Steal"]), new("Skeleton", ["Bones", "Halloween", "Body", "Skull"]), new("Bubble bath", ["Water", "Foam", "Relax", "Tub"]),
        new("Monster", ["Scary", "Frankenstein", "Bed", "Creature"]), new("Scientist", ["Laboratory", "Experiment", "White coat", "Einstein"]), new("Lightning", ["Thunder", "Storm", "Flash", "Electric"]),
        new("Whoopee cushion", ["Noise", "Joke", "Air", "Chair"]), new("Brussels sprout", ["Christmas", "Green", "Vegetable", "Dinner"]), new("Lawnmower", ["Grass", "Cut", "Garden", "Machine"]),
        new("Fancy dress", ["Costume", "Party", "Outfit", "Wear"]), new("Treasure map", ["X", "Pirate", "Find", "Gold"])
    ];
}

public static class QuizStatements
{
    public static readonly Statement[] All =
    [
        new("A tomato is a fruit", true), new("Sharks are mammals", false), new("The moon is bigger than the Earth", false), new("Honey can last for thousands of years", true),
        new("Goldfish only remember things for three seconds", false), new("Venus is hotter than Mercury", true), new("Spiders are insects", false), new("Bananas grow on trees with wooden trunks", false),
        new("Sound travels faster than light", false), new("A snail can have thousands of teeth", true), new("The Great Wall of China is easy to see from the moon", false), new("Scotland has more than 700 islands", true),
        new("An ostrich's eye is bigger than its brain", true), new("Penguins live at the North Pole", false), new("Mount Everest is in Africa", false), new("Carrots were first grown on the moon", false),
        new("Lightning never strikes the same place twice", false), new("A cow's stomach has four parts", true), new("Diamonds are made of carbon", true), new("The capital of Turkey is Istanbul", false),
        new("The capital of Canada is Ottawa", true), new("Bats are blind", false), new("An octopus has blue blood", true), new("Humans use only ten per cent of their brains", false),
        new("Antarctica is a continent", true), new("All 12 months have at least 28 days", true), new("Napoleon was tiny for his time", false), new("Peanuts are not really nuts", true),
        new("The Atlantic is the biggest ocean", false), new("A group of lions is called a pride", true), new("Frogs start life as tadpoles", true), new("Vikings discovered Australia", false),
        new("The Statue of Liberty was a gift from France", true), new("Chameleons change colour only to hide", false), new("Water boils at 100 degrees Celsius at sea level", true), new("Gold floats in water", false),
        new("There are 60 seconds in an hour", false), new("Bulls get angry because they see red", false), new("The Mona Lisa was painted by Leonardo da Vinci", true), new("Romeo and Juliet was written by Charles Dickens", false),
        new("A crab has ten legs, counting its claws", true), new("Camels store water in their humps", false), new("The Earth goes round the sun", true), new("The sun is a star", true),
        new("Mars is known as the Red Planet", true), new("Jupiter is the smallest planet", false), new("Dolphins are fish", false), new("An adult has more bones than a baby", false),
        new("Tea comes from a plant", true), new("Coffee beans are really seeds", true), new("Chocolate comes from cacao beans", true), new("Potatoes grow above ground on bushes", false),
        new("Wales has a dragon on its flag", true), new("Ireland's flag has a harp on it", false), new("Japan's flag has a red circle", true), new("The Union Jack has green in it", false),
        new("Big Ben is really the name of the bell", true), new("The Thames runs through Birmingham", false), new("York is in Yorkshire", true), new("Snowdon is the tallest mountain in Scotland", false),
        new("Ben Nevis is the tallest mountain in the UK", true), new("The Isle of Wight is in the North Sea", false), new("Sydney is the capital of Australia", false), new("Brazil's main language is Portuguese", true),
        new("Rome is the capital of Italy", true), new("Egypt is in Africa", true), new("Iceland is bigger than Greenland", false), new("The Amazon is in South America", true),
        new("A football match normally lasts 90 minutes", true), new("A rugby union team starts with 11 players", false), new("Wimbledon is played on grass", true), new("Snooker's black ball is worth seven points", true),
        new("There are four aces in a pack of cards", true), new("Darts players throw four darts each turn", false), new("The Olympics are held every two weeks", false), new("A hat-trick is three goals", true),
        new("Shrek is an ogre", true), new("Homer Simpson's hair is blue", false), new("Mickey Mouse has a dog called Pluto", true), new("Harry Potter's owl is called Hedwig", true),
        new("Darth Vader is Luke Skywalker's uncle", false), new("James Bond is agent 008", false), new("Nemo is a clownfish", true), new("Winnie-the-Pooh lives in Sherwood Forest", false),
        new("Frankenstein is the scientist, not the monster", true), new("Dracula was written by Agatha Christie", false), new("The Beatles had four members", true), new("A piano has strings inside it", true),
        new("A flute is played with a bow", false), new("A century is 100 years", true), new("A dozen is 13", false), new("A triangle has three sides", true),
        new("A square has five corners", false), new("Half of 90 is 45", true), new("Seven eights are 54", false), new("Nine nines are 81", true),
        new("A leap year has 366 days", true), new("April has 31 days", false), new("Christmas Day is in the winter in Australia", false), new("Boxing Day is on the 26th of December", true),
        new("Santa's reindeer include Dasher and Dancer", true), new("Rudolph has a green nose", false), new("Reindeer eyes change colour with the seasons", true), new("Turkeys come from Turkey", false),
        new("Your heart is a muscle", true), new("Adults have 50 teeth", false), new("Fingernails grow faster than toenails", true), new("Sneezes come out of your ears", false),
        new("Queen Victoria reigned longer than Elizabeth II", false), new("The Romans invaded Britain", true), new("Henry VIII had eight wives", false), new("The Titanic sank on its first voyage", true)
    ];
}
