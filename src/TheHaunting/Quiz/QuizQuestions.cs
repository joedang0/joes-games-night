namespace TheHaunting.Quiz;

/// <param name="Right">Always written first. The game mixes the answers up.</param>
public record QuizQuestion(string Topic, string Text, string Right, params string[] Wrong);

public static class QuizQuestions
{
    private const string Food = "Food and drink";
    private const string Animals = "Animals";
    private const string History = "History";
    private const string Places = "Places";
    private const string Screen = "Films and TV";
    private const string Music = "Music";
    private const string Science = "Science and space";
    private const string Sport = "Sport and games";
    private const string Body = "The human body";
    private const string Odd = "Odd but true";

    public static readonly string[] Topics = [Food, Animals, History, Places, Screen, Music, Science, Sport, Body, Odd];

    public static readonly QuizQuestion[] All =
    [
        new(Food, "What is hummus mainly made from?", "Chickpeas", "Lentils", "Butter beans", "Cashew nuts"),
        new(Food, "Which nut is marzipan made from?", "Almonds", "Hazelnuts", "Walnuts", "Pistachios"),
        new(Food, "What is Cornish Yarg cheese traditionally wrapped in?", "Nettle leaves", "Vine leaves", "Cabbage leaves", "Seaweed"),
        new(Food, "The croissant's ancestor, the kipferl, comes from which country?", "Austria", "Belgium", "Spain", "Portugal"),
        new(Food, "Which fruit wears its seeds on the outside?", "Strawberry", "Raspberry", "Kiwi", "Fig"),
        new(Food, "Which spice costs the most by weight?", "Saffron", "Vanilla", "Cinnamon", "Cardamom"),
        new(Food, "What is tofu made from?", "Soya beans", "Rice", "Chickpeas", "Coconut"),
        new(Food, "To a botanist, which of these is really a berry?", "Banana", "Strawberry", "Raspberry", "Blackberry"),
        new(Food, "What does a sommelier know all about?", "Wine", "Cheese", "Bread", "Chocolate"),
        new(Food, "Which country invented the Hawaiian pizza?", "Canada", "The USA", "Italy", "Australia"),
        new(Food, "What are the bubbles in bubble tea usually made from?", "Tapioca", "Gelatine", "Rice", "Sugar"),
        new(Food, "Which fish goes into traditional Worcestershire sauce?", "Anchovies", "Sardines", "Mackerel", "Tuna"),
        new(Food, "What does \"al dente\" mean in Italian?", "To the tooth", "In the pot", "Nearly there", "Well salted"),
        new(Food, "Which pasta's name means \"little worms\"?", "Vermicelli", "Linguine", "Penne", "Farfalle"),

        new(Animals, "How many hearts does an octopus have?", "Three", "One", "Two", "Eight"),
        new(Animals, "What do you call a group of flamingos?", "A flamboyance", "A parade", "A blush", "A tangle"),
        new(Animals, "What is a baby puffin called?", "A puffling", "A puffet", "A chicklet", "A squab"),
        new(Animals, "Which animal's fingerprints look almost exactly like a person's?", "Koala", "Sloth", "Raccoon", "Otter"),
        new(Animals, "What colour is a polar bear's skin?", "Black", "White", "Pink", "Grey"),
        new(Animals, "Which bird can fly backwards?", "Hummingbird", "Swift", "Kingfisher", "Robin"),
        new(Animals, "What do sea otters sometimes do so they don't drift apart while asleep?", "Hold hands", "Bite each other's tails", "Take turns to stay awake", "Sleep in a pile"),
        new(Animals, "What is the world's largest lizard?", "Komodo dragon", "Green iguana", "Bearded dragon", "Giant gecko"),
        new(Animals, "Which of these mammals lays eggs?", "Platypus", "Armadillo", "Sloth", "Kangaroo"),
        new(Animals, "What is a female fox called?", "Vixen", "Sow", "Doe", "Jill"),
        new(Animals, "What do you call a group of crows?", "A murder", "A parliament", "A gaggle", "A mischief"),
        new(Animals, "A giraffe has the same number of which bones as you do?", "Neck bones", "Ribs", "Toe bones", "Tail bones"),
        new(Animals, "What does a butterfly taste with?", "Its feet", "Its wings", "Its eyes", "Its tummy"),
        new(Animals, "Which is the only mammal that can truly fly?", "Bat", "Flying squirrel", "Sugar glider", "Flying lemur"),

        new(History, "In which year did the Titanic sink?", "1912", "1905", "1918", "1923"),
        new(History, "In 1974, what was the first thing sold by scanning its barcode?", "Chewing gum", "Baked beans", "A newspaper", "A loaf of bread"),
        new(History, "In 1896 Britain won a war in under an hour. Who against?", "Zanzibar", "Malta", "Iceland", "Tonga"),
        new(History, "Who stayed in orbit while Armstrong and Aldrin walked on the moon?", "Michael Collins", "Yuri Gagarin", "Jim Lovell", "John Glenn"),
        new(History, "The Great Fire of London started in what kind of shop?", "A bakery", "A candle maker's", "A blacksmith's", "A tavern"),
        new(History, "What did the Romans call London?", "Londinium", "Eboracum", "Aquae Sulis", "Deva"),
        new(History, "In 1932, the Australian army was sent out to fight what?", "Emus", "Rabbits", "Kangaroos", "Crocodiles"),
        new(History, "Real Viking helmets almost certainly didn't have what?", "Horns", "Nose guards", "Any metal", "Padding"),
        new(History, "Who built Machu Picchu?", "The Incas", "The Aztecs", "The Mayans", "The Spanish"),
        new(History, "In which year did the Berlin Wall come down?", "1989", "1979", "1985", "1993"),
        new(History, "Which ship took the Pilgrims to America in 1620?", "The Mayflower", "The Golden Hind", "The Cutty Sark", "The Endeavour"),
        new(History, "Which toy started out as a wallpaper cleaner?", "Play-Doh", "Slinky", "Silly String", "Stickle Bricks"),
        new(History, "Which of these came first?", "The Great Wall of China", "The Eiffel Tower", "The Taj Mahal", "St Paul's Cathedral"),
        new(History, "How many wives did Henry VIII have?", "Six", "Five", "Seven", "Eight"),

        new(Places, "What is the capital of Australia?", "Canberra", "Sydney", "Melbourne", "Perth"),
        new(Places, "Which country has the most lakes?", "Canada", "Finland", "Russia", "The USA"),
        new(Places, "What is the smallest country in the world?", "Vatican City", "Monaco", "San Marino", "Malta"),
        new(Places, "Which country's flag is the only one that isn't a square or a rectangle?", "Nepal", "Bhutan", "Switzerland", "Qatar"),
        new(Places, "Counting its overseas territories, which country has the most time zones?", "France", "Russia", "The USA", "China"),
        new(Places, "Deserts can be cold. So which is the biggest in the world?", "Antarctica", "The Sahara", "The Gobi", "The Kalahari"),
        new(Places, "Which country's web addresses end in .de?", "Germany", "Denmark", "The Netherlands", "Sweden"),
        new(Places, "Which two countries share the longest border?", "Canada and the USA", "Russia and China", "Chile and Argentina", "India and Pakistan"),
        new(Places, "What is Scotland's national animal?", "The unicorn", "The red deer", "The Highland cow", "The golden eagle"),
        new(Places, "The top of Everest is on the border of Nepal and where?", "China", "India", "Bhutan", "Pakistan"),
        new(Places, "Which big city sits in both Europe and Asia?", "Istanbul", "Cairo", "Athens", "Dubai"),
        new(Places, "Which river runs through Paris?", "The Seine", "The Loire", "The Rhine", "The Danube"),
        new(Places, "In which county is Land's End?", "Cornwall", "Devon", "Dorset", "Kent"),
        new(Places, "Which is the only one of America's Great Lakes entirely inside the USA?", "Michigan", "Superior", "Huron", "Erie"),

        new(Screen, "What is Coronation Street's pub called?", "The Rovers Return", "The Queen Vic", "The Woolpack", "The Nag's Head"),
        new(Screen, "What is Wallace's favourite cheese in Wallace and Gromit?", "Wensleydale", "Cheddar", "Stilton", "Red Leicester"),
        new(Screen, "In Fawlty Towers, where is Manuel from?", "Barcelona", "Madrid", "Seville", "Lisbon"),
        new(Screen, "What does Paddington keep under his hat?", "A marmalade sandwich", "A map of London", "A jar of honey", "A pocket watch"),
        new(Screen, "What colour are Dorothy's shoes in the film of The Wizard of Oz?", "Ruby red", "Silver", "Gold", "Emerald green"),
        new(Screen, "What is Wilson in the film Cast Away?", "A volleyball", "A coconut", "A parrot", "A crab"),
        new(Screen, "In the first Home Alone, where is the family flying to?", "Paris", "London", "Rome", "Florida"),
        new(Screen, "What is the snowman called in Frozen?", "Olaf", "Sven", "Kristoff", "Hans"),
        new(Screen, "Del Boy's van says New York, Paris and where?", "Peckham", "Margate", "Brixton", "Hackney"),
        new(Screen, "What is the Grinch's dog called?", "Max", "Rex", "Buster", "Rudolph"),
        new(Screen, "Which Christmas film is about Buddy, raised at the North Pole?", "Elf", "Fred Claus", "Jingle All the Way", "Arthur Christmas"),
        new(Screen, "Who is James Bond's gadget man?", "Q", "M", "R2", "Jaws"),
        new(Screen, "What is the name of the lion in Narnia?", "Aslan", "Simba", "Mufasa", "Alex"),
        new(Screen, "What does Doctor Who's TARDIS look like from the outside?", "A police box", "A phone box", "A wardrobe", "A lift"),

        new(Music, "What does a luthier make?", "Guitars and violins", "Drums", "Pianos", "Trumpets"),
        new(Music, "Which band sang Dancing Queen?", "ABBA", "Boney M", "The Bee Gees", "Blondie"),
        new(Music, "How many strings does a violin have?", "Four", "Five", "Six", "Eight"),
        new(Music, "Who sang Rolling in the Deep?", "Adele", "Amy Winehouse", "Duffy", "Dido"),
        new(Music, "Which member of Queen has a doctorate in astrophysics?", "Brian May", "Roger Taylor", "John Deacon", "Freddie Mercury"),
        new(Music, "What does \"forte\" tell a musician to do?", "Play loudly", "Play slowly", "Play quickly", "Stop"),
        new(Music, "Which composer kept writing music after he went deaf?", "Beethoven", "Mozart", "Vivaldi", "Chopin"),
        new(Music, "Which country won Eurovision in 1974 with Waterloo?", "Sweden", "Norway", "Denmark", "Finland"),
        new(Music, "Which group told us to \"spice up your life\"?", "Spice Girls", "All Saints", "Bananarama", "Sugababes"),
        new(Music, "Who was Candle in the Wind first written about?", "Marilyn Monroe", "Judy Garland", "Grace Kelly", "Audrey Hepburn"),
        new(Music, "In which year did Wham! first release Last Christmas?", "1984", "1979", "1989", "1994"),
        new(Music, "Which singer was born Reginald Dwight?", "Elton John", "David Bowie", "Cliff Richard", "Sting"),
        new(Music, "Which city were the Beatles from?", "Liverpool", "Manchester", "London", "Birmingham"),
        new(Music, "Which instrument did Louis Armstrong play?", "Trumpet", "Saxophone", "Piano", "Double bass"),

        new(Science, "Which planet is closest to the sun?", "Mercury", "Venus", "Mars", "Earth"),
        new(Science, "What is the chemical symbol Au?", "Gold", "Silver", "Aluminium", "Argon"),
        new(Science, "Which planet would float, if you had a big enough bath?", "Saturn", "Mars", "Venus", "Mercury"),
        new(Science, "What is the hardest natural material here?", "Diamond", "Quartz", "Granite", "Iron"),
        new(Science, "Which gas do plants take in to make their food?", "Carbon dioxide", "Oxygen", "Nitrogen", "Helium"),
        new(Science, "Which planet has the Great Red Spot?", "Jupiter", "Mars", "Neptune", "Saturn"),
        new(Science, "What does a barometer measure?", "Air pressure", "Rainfall", "Wind speed", "Humidity"),
        new(Science, "Which metal is a liquid at room temperature?", "Mercury", "Lead", "Tin", "Zinc"),
        new(Science, "Roughly how long does sunlight take to reach us?", "8 minutes", "8 seconds", "An hour", "A day"),
        new(Science, "What did Alexander Fleming discover?", "Penicillin", "Gravity", "X-rays", "Insulin"),
        new(Science, "Where would you find the Sea of Tranquillity?", "On the moon", "Near Greece", "On Mars", "Off Japan"),
        new(Science, "What does a volcanologist study?", "Volcanoes", "Vultures", "Earthquakes", "Stars"),
        new(Science, "At what temperature in Fahrenheit does water boil?", "212", "100", "180", "451"),
        new(Science, "What is dry ice?", "Frozen carbon dioxide", "Frozen nitrogen", "Frozen salt water", "Very old ice"),

        new(Sport, "How many players does a netball team have on court?", "Seven", "Five", "Six", "Nine"),
        new(Sport, "In which sport would you see a Fosbury flop?", "High jump", "Diving", "Gymnastics", "Pole vault"),
        new(Sport, "What is the usual maximum break in snooker?", "147", "180", "170", "127"),
        new(Sport, "How long is a marathon, to the nearest mile?", "26 miles", "24 miles", "28 miles", "30 miles"),
        new(Sport, "What is 40-40 called in tennis?", "Deuce", "Love", "Advantage", "Let"),
        new(Sport, "What colour is the very middle of an archery target?", "Yellow", "Red", "Black", "Blue"),
        new(Sport, "Which chess piece can jump over others?", "Knight", "Bishop", "Rook", "Queen"),
        new(Sport, "What is the most you can score with one dart?", "60", "50", "40", "180"),
        new(Sport, "What do the five Olympic rings stand for?", "Five parts of the world", "The first five sports", "The first five hosts", "Five days of sport"),
        new(Sport, "Which football team plays at Anfield?", "Liverpool", "Everton", "Leeds United", "Newcastle United"),
        new(Sport, "Which sport did an astronaut play on the moon in 1971?", "Golf", "Football", "Cricket", "Tennis"),
        new(Sport, "What is a birdie in golf?", "One under par", "Two under par", "One over par", "A hole in one"),
        new(Sport, "In curling, how do players help the stone go further?", "They sweep the ice", "They blow on it", "They push it again", "They warm it up"),
        new(Sport, "Which county holds the famous cheese-rolling race at Cooper's Hill?", "Gloucestershire", "Somerset", "Cheshire", "Leicestershire"),

        new(Body, "What is your body's largest organ?", "Skin", "Liver", "Lungs", "Brain"),
        new(Body, "How many bones does an adult usually have?", "206", "186", "226", "306"),
        new(Body, "Where is your smallest bone?", "In your ear", "In your nose", "In your little finger", "In your little toe"),
        new(Body, "What is the proper name for the kneecap?", "Patella", "Femur", "Tibia", "Scapula"),
        new(Body, "What are you doing if you're sternutating?", "Sneezing", "Snoring", "Hiccuping", "Yawning"),
        new(Body, "What colour is the blood in your veins?", "Dark red", "Blue", "Purple", "Green"),
        new(Body, "Which part of the eye gets its oxygen straight from the air?", "Cornea", "Iris", "Retina", "Pupil"),
        new(Body, "How many teeth is a full adult set, with wisdom teeth?", "32", "28", "30", "36"),
        new(Body, "Your funny bone isn't a bone. What are you really hitting?", "A nerve", "A muscle", "A vein", "A tendon"),
        new(Body, "What does an ophthalmologist look after?", "Eyes", "Ears", "Feet", "Skin"),
        new(Body, "Which vitamin does your skin make in sunlight?", "Vitamin D", "Vitamin A", "Vitamin C", "Vitamin K"),
        new(Body, "What does a baby have more of than an adult?", "Bones", "Teeth", "Blood", "Toes"),
        new(Body, "What is horripilation?", "Goosebumps", "Bad breath", "Nightmares", "Split ends"),
        new(Body, "What does the pancreas make to control blood sugar?", "Insulin", "Adrenaline", "Bile", "Melatonin"),

        new(Odd, "What is the plastic tip of a shoelace called?", "An aglet", "A ferrule", "A grommet", "A toggle"),
        new(Odd, "What is coulrophobia a fear of?", "Clowns", "Buttons", "Peanut butter", "Balloons"),
        new(Odd, "In Switzerland, you can't keep just one of which pet?", "Guinea pig", "Dog", "Tortoise", "Snake"),
        new(Odd, "Where are some of the ashes of the man who designed the Pringles tube?", "In a Pringles tube", "In space", "Under a crisp factory", "In a time capsule"),
        new(Odd, "What did Nintendo make when it started in 1889?", "Playing cards", "Toy trains", "Umbrellas", "Radios"),
        new(Odd, "What colour is an aeroplane's black box?", "Orange", "Black", "White", "Blue"),
        new(Odd, "What was bubble wrap first meant to be?", "Wallpaper", "A life jacket", "A mattress", "A swimming cap"),
        new(Odd, "What do you call a group of wombats?", "A wisdom", "A waddle", "A cuddle", "A wobble"),
        new(Odd, "Which letter isn't in the name of any US state?", "Q", "Z", "X", "J"),
        new(Odd, "Which number has its letters in alphabetical order?", "Forty", "Eleven", "Sixty", "Ninety"),
        new(Odd, "Italians call the @ sign after which animal?", "Snail", "Elephant", "Cat", "Worm"),
        new(Odd, "On a hot day, roughly how much can the Eiffel Tower grow?", "15 centimetres", "1 millimetre", "2 metres", "10 metres"),
        new(Odd, "In 1981, the people of Sunol in California elected what as honorary mayor?", "A dog", "A goat", "A parrot", "A pumpkin"),
        new(Odd, "What is the dot over a letter i called?", "A tittle", "A dibble", "A speck", "A jot")
    ];
}
