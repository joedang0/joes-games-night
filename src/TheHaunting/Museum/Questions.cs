namespace TheHaunting.Museum;

/// <param name="Text">"[your|their]" is how it reads to the person it's about, then to everybody else.</param>
/// <param name="Stock">Fakes the museum can make up by itself. Drawings have none.</param>
public record Question(string Text, string[] Stock)
{
    public string ToThem => Regexes.Choice().Replace(Text, m => m.Groups[1].Value);

    public string About(string name) => Regexes.Choice().Replace(Text, m => m.Groups[2].Value).Replace("{name}", name);
}

internal static partial class Regexes
{
    [System.Text.RegularExpressions.GeneratedRegex(@"\[([^|\]]*)\|([^\]]*)\]")]
    public static partial System.Text.RegularExpressions.Regex Choice();
}

/// <summary>Everything the museum can ask. All clean enough for the whole family.</summary>
public static class Questions
{
    private static Question Q(string text, params string[] stock) => new(text, stock);

    /// <summary>The first half: true things from their real life.</summary>
    public static readonly Question[] Facts =
    [
        Q("What's the worst present [you've|{name} has] ever been given?", "A single oven glove", "Somebody else's birthday card", "A calendar for last year"),
        Q("What did [you|{name}] want to be when [you were|they were] seven?", "A lollipop lady", "The person who drives the Zamboni", "A horse"),
        Q("What food would [you|{name}] happily never see again?", "Cottage cheese", "Tinned peaches", "Beetroot, in any form"),
        Q("What's the oddest thing [you've|{name} has] ever eaten?", "Dog biscuits, on purpose", "Cold gravy, with a spoon", "A candle that looked like fudge"),
        Q("What's [your|{name}'s] most useless talent?", "Naming biscuits by smell", "Walking downstairs backwards", "Whistling through a straw"),
        Q("Which song [do you|does {name}] secretly love?", "Agadoo", "The Birdie Song", "The theme from Postman Pat"),
        Q("What's the silliest thing [you've|{name} has] ever been frightened of?", "Garden gnomes", "The noise the hoover makes", "Escalators"),
        Q("What was [your|{name}'s] first ever job?", "Folding napkins in a hotel", "Paper round, sacked after a week", "Handing out leaflets as a giant carrot"),
        Q("What did [you|{name}] get told off for most at school?", "Humming", "Swinging on chairs", "Selling sweets behind the bike shed"),
        Q("What's the longest [you've|{name} has] gone without doing the washing up?", "Nine days", "Until the plates ran out", "A whole bank holiday weekend"),
        Q("What's in [your|{name}'s] kitchen drawer that really shouldn't be?", "A doorbell", "Eleven dead batteries", "Somebody else's keys"),
        Q("What does everyone always tease [you|{name}] about?", "Being late", "Their parking", "The way they eat crisps"),
        Q("What's the most embarrassing thing [you've|{name} has] ever worn?", "A matching family tracksuit", "Shoes from two different pairs", "A cape, to a job interview"),
        Q("What was the name of [your|{name}'s] favourite childhood toy?", "Mr Wobbles", "Kevin", "Big Pig"),
        Q("What [do you|does {name}] always forget to pack?", "Pants", "A toothbrush", "The tickets"),
        Q("What does [your|{name}'s] shopping list always have on it?", "Emergency biscuits", "Something nobody can read", "Batteries, but never the right ones"),
        Q("What [do you|does {name}] do when nobody's watching?", "Sing to the fridge", "Practise acceptance speeches", "Slide across the kitchen in socks"),
        Q("What's [your|{name}'s] worst habit?", "Reading out road signs", "Leaving one sip in every mug", "Finishing other people's jigsaws"),
        Q("What's the worst haircut [you've|{name} has] ever had?", "A home perm", "Something called The Pineapple", "One done with kitchen scissors"),
        Q("What's the best thing [you've|{name} has] ever cooked?", "Beans on toast, with cheese", "A trifle that stayed up", "Soup, by accident"),
        Q("What's the worst thing [you've|{name} has] ever cooked?", "A grey omelette", "Rice that needed a chisel", "Lasagne with the plastic still on"),
        Q("What was [your|{name}'s] first pet called?", "Gerald", "Fish Number Two", "Sir Barksalot"),
        Q("What does [your|{name}'s] perfect Sunday look like?", "In bed until it's Monday", "A roast, then a nap, then another roast", "Wandering round a garden centre"),
        Q("What's the strangest place [you've|{name} has] fallen asleep?", "In a wheelbarrow", "At a drum concert", "On a stranger's shoulder"),
        Q("What [do you|does {name}] say far too often?", "Ooh, that's clever", "I'm not being funny, but", "We used to have one of those"),
        Q("What was the last thing that made [you|{name}] cry with laughter?", "A video of a goat", "Somebody falling off a pouffe", "A very serious man losing his hat"),
        Q("What job would [you|{name}] be absolutely terrible at?", "Bomb disposal", "Librarian", "Hostage negotiator"),
        Q("What's the most money [you've|{name} has] ever wasted?", "Two hundred pounds on a bread maker", "A year's gym membership", "A signed photo of nobody famous"),
        Q("What [do you|does {name}] always order at the chippy?", "Just scraps", "A battered sausage and a pickled egg", "Chips, then everyone else's chips"),
        Q("What would [you|{name}] save first if the house was on fire?", "The good scissors", "The cheese", "The Wi-Fi router"),
        Q("What's [your|{name}'s] earliest memory?", "Eating sand", "Being chased by a goose", "Getting stuck in a cat flap"),
        Q("What's the worst holiday [you've|{name} has] ever been on?", "Four days in a leaking tent", "A coach trip to a closed zoo", "The one with the wasps"),
        Q("Who was [your|{name}'s] first celebrity crush?", "A weather presenter", "One of the Gladiators", "The man from the gravy advert"),
        Q("What [do you|does {name}] refuse to share?", "Chips", "The big blanket", "The last roast potato"),
        Q("What's the biggest fib [you|{name}] told as a child?", "Their dad was an astronaut", "The dog did the drawing on the wall", "They were allergic to maths"),
        Q("What does [your|{name}'s] phone background show?", "A blurry thumb", "Somebody else's dog", "The one it came with"),
        Q("What's the oldest thing in [your|{name}'s] fridge?", "A jar of mint sauce from another decade", "Half a lemon with a beard", "Something in foil nobody dares open"),
        Q("What always gets [you|{name}] out of bed?", "The smell of bacon", "Fear", "The bin lorry"),
        Q("What was [your|{name}'s] nickname at school?", "Biscuits", "The Professor", "Wheels"),
        Q("What's the bravest thing [you've|{name} has] ever done?", "Picked up a really big spider", "Sent back a soup", "Gone down the red slide"),
        Q("What does everyone get wrong about [you|{name}]?", "They're not actually from Wales", "They do like dancing", "They can swim, just not on purpose"),
        Q("What's the silliest thing [you've|{name} has] argued about?", "Whether a tomato is a berry", "How to load a dishwasher", "Who invented the spoon"),
        Q("What's [your|{name}'s] signature dance move?", "The lawnmower", "Pointing at the ceiling", "Standing near the buffet"),
        Q("What would [you|{name}] do with a day off and no phone?", "Look for the phone", "Rearrange the shed", "Talk to pigeons"),
        Q("What was the worst photo ever taken of [you|{name}]?", "Mid-sneeze at a wedding", "The passport one", "On a log flume, holding a pasty"),
        Q("What makes [you|{name}] unreasonably cross?", "People who stop at the top of escalators", "Loud crisps", "Wet sleeves"),
        Q("What's the last thing [you|{name}] pretended to understand?", "Football's offside rule", "Pensions", "A wine list"),
        Q("What sport [are you|is {name}] best at?", "Competitive sitting", "Crazy golf", "Running for a bus"),
        Q("What's the best thing [you've|{name} has] ever found?", "A tenner in an old coat", "A shoe exactly their size", "A left-handed potato peeler"),
        Q("What did [you|{name}] think was true for far too long?", "Ponies are baby horses", "The moon follows your car", "Narwhals aren't real"),
        Q("What [do you|does {name}] buy every single time [you go|they go] shopping?", "More teabags, just in case", "Something from the middle aisle", "Yet another bag for life"),
        Q("What's the longest queue [you've|{name} has] ever joined, and what for?", "Two hours for a doughnut", "An hour, for the wrong queue", "All morning, to see a big pumpkin"),
        Q("What is there far too much of in [your|{name}'s] house?", "Tupperware lids", "Cushions", "Charging cables for nothing"),
        Q("What's the strangest compliment [you've|{name} has] ever been given?", "Nice elbows", "You'd make a lovely scarecrow", "You walk like a duke"),
        Q("Which film can [you|{name}] quote all the way through?", "Shrek", "The Muppet Christmas Carol", "Paddington 2"),
        Q("What was [your|{name}'s] worst ever fancy dress?", "A sad bee", "A traffic cone", "A ghost with a duvet still on"),
        Q("What's the first thing [you|{name}] would buy with a lottery win?", "A second fridge", "A drawbridge", "New slippers for everybody"),
        Q("What [do you|does {name}] do that's secretly quite posh?", "Uses a butter dish", "Owns a fish knife", "Says napkin"),
        Q("What's [your|{name}'s] go-to excuse?", "The traffic was awful", "I thought it was tomorrow", "The dog looked poorly"),
        Q("What's the weirdest dream [you|{name}] can remember?", "Being married to a lighthouse", "Teeth made of toast", "A swan reading the news"),
        Q("What snack could [you|{name}] eat for ever?", "Cheesy puffs", "Pickled onions", "The icing off other people's cake"),
        Q("What [have you|has {name}] broken and never owned up to?", "Grandma's china shepherdess", "A neighbour's greenhouse", "The office photocopier"),
        Q("What's the worst thing about sitting next to [you|{name}] on a plane?", "The elbows", "A running commentary", "The egg sandwiches"),
        Q("What's the best advice [you've|{name} has] ever ignored?", "Don't touch that, it's hot", "Read the instructions first", "Measure it twice"),
        Q("What did [you|{name}] spend [your|their] first wages on?", "A lava lamp", "Four hundred sweets", "A very bad jacket"),
        Q("What's the most rebellious thing [you've|{name} has] ever done?", "Ran in a museum", "Kept a library book", "Ate a grape before paying"),
        Q("What can't [you|{name}] leave the house without?", "Lip balm", "Checking the oven four times", "A sensible coat"),
        Q("What's the most boring thing [you|{name}] genuinely [enjoy|enjoys]?", "Descaling the kettle", "Watching canal boats", "Alphabetising the spices"),
        Q("What would [your|{name}'s] neighbours say about [you|them]?", "Lovely, but the singing", "Never seen them", "Very keen on their bins"),
        Q("What [do you|does {name}] always do at a wedding?", "Cry before it starts", "Find the buffet first", "Start the conga")
    ];

    /// <summary>The second half: things that haven't happened, yet.</summary>
    public static readonly Question[] WhatIfs =
    [
        Q("What would [you|{name}] end up on the news for?", "Getting stuck in a vending machine", "Finding a potato that looks like the King", "Accidentally opening a supermarket"),
        Q("[You're|{name} is] Prime Minister. What's the first new law?", "Naps are compulsory", "No meetings after lunch", "Every dog must be introduced"),
        Q("What would [your|{name}'s] superhero power be?", "Always finding a parking space", "Knowing who last had the scissors", "Talking to sheep"),
        Q("[You open|{name} opens] a shop. What does it sell?", "Only left shoes", "Second-hand candles", "Hats for tortoises"),
        Q("What's the title of [your|{name}'s] life story?", "Sorry I'm Late", "It Seemed Like a Good Idea", "Who Moved My Mug?"),
        Q("What would [your|{name}'s] signature perfume smell of?", "Toast", "Wet dog and confidence", "A garage in summer"),
        Q("[You're|{name} is] stuck on a desert island. What does [your|their] first message in a bottle say?", "Did I leave the iron on?", "No rush, it's quite nice", "Please send mayonnaise"),
        Q("What would [you|{name}] rob a bank to pay for?", "A hot tub shaped like a teapot", "Better cheese", "A statue of themselves"),
        Q("What does [your|{name}'s] pet really think of [you|them]?", "Good staff, poor singing", "They're just the tin opener", "It's planning something"),
        Q("[You've|{name} has] invented a new sandwich. What's in it?", "Another, smaller sandwich", "Crisps, chips and regret", "Fish fingers and custard"),
        Q("What would [you|{name}] get wrong on a first day as a surgeon?", "Leaving a sandwich in the patient", "Doing the other leg", "Fainting before the patient"),
        Q("What would [you|{name}] do on day one as King or Queen?", "Move the palace nearer the shops", "Knight the cat", "Cancel Mondays"),
        Q("What's the worst thing [you|{name}] could say at a job interview?", "How soon is lunch?", "I've brought my mum", "My weakness is stairs"),
        Q("[You wake|{name} wakes] up as an animal. Which one?", "A disappointed owl", "A very round pigeon", "The slowest sheep"),
        Q("What would [you|{name}] put in a time capsule?", "One perfect chip", "A strongly worded letter", "All the odd socks"),
        Q("What's [your|{name}'s] villain name?", "The Tutter", "Doctor Damp", "The Crumb"),
        Q("What's [your|{name}'s] evil plan to take over the world?", "Swap everyone's left and right shoes", "Melt all the ice cream", "Make every door say push when it's pull"),
        Q("What would [your|{name}'s] own TV show be called?", "Bin Day with a Stranger", "Can I Pet That?", "Shed Secrets"),
        Q("Aliens land and meet [you|{name}] first. What happens?", "They're offered a cup of tea", "They leave straight away", "A long chat about parking"),
        Q("What would [you|{name}] be Olympic champion of?", "Synchronised snoring", "The 100 metre dither", "Getting the last biscuit"),
        Q("What's written on [your|{name}'s] statue in the town square?", "Never knowingly on time", "Do not feed", "They meant well"),
        Q("What would [you|{name}] get banned from?", "Every buffet in Blackpool", "The self-checkout", "Pub quizzes, for arguing"),
        Q("[You've|{name} has] been given a boat. What's it called?", "Gravy Boat", "Sink or Swim", "The Unsinkable Two"),
        Q("What would [you|{name}] swap all [your|their] worldly goods for?", "A decent night's sleep", "A pony with a hat", "A lifetime of roast potatoes"),
        Q("What would [your|{name}'s] museum gift shop sell?", "Novelty rubbers and disappointment", "A tea towel of their face", "Fridge magnets, slightly damp"),
        Q("[You join|{name} joins] the circus. What's the act?", "The Reluctant Trapeze", "Juggling one ball", "Being fired out of a small cannon"),
        Q("What would [you|{name}] whisper to a horse?", "I know what you did", "Nice shoes", "Which way to the station?"),
        Q("What's the most likely reason [you'd|{name} would] be late to [your|their] own party?", "Couldn't find the other shoe", "Went to the wrong house and stayed", "Was having a quick sit down"),
        Q("What does [your|{name}'s] autopilot say?", "Mm, lovely", "Turn around when possible", "Has anyone seen my glasses?"),
        Q("[You've|{name} has] trained a parrot. What does it say?", "Shut the door!", "Is it five o'clock yet?", "Not that jumper"),
        Q("What would [you|{name}] be famous for in Ancient Rome?", "Tripping over the toga", "Inventing the queue", "Losing to a small lion"),
        Q("What would [you|{name}] take to a sword fight by mistake?", "A baguette", "An umbrella", "The instructions"),
        Q("What's [your|{name}'s] secret plan for retirement?", "Seven sheds", "Moving in with the children, unannounced", "Becoming a full-time tutter"),
        Q("What would make [you|{name}] storm out of a restaurant?", "Chips served in a tiny bucket", "A foam", "Being told the plate is hot"),
        Q("What would [you|{name}] do if [you were|they were] invisible for a day?", "Move everybody's mugs", "Finally eat in peace", "Ride a carousel for free"),
        Q("What's the warning label on [you|{name}]?", "May contain nuts", "Do not wake before nine", "Contents may shout at the television"),
        Q("[You've|{name} has] discovered a new planet. What's it called?", "Mars, But Nicer", "Planet of the Naps", "Not Another One"),
        Q("What would [you|{name}] haunt, as a ghost?", "A carpet warehouse", "The biscuit tin", "A motorway service station"),
        Q("What would a robot version of [you|{name}] keep repeating?", "Where are my keys?", "Kettle on! Kettle on!", "I told you so"),
        Q("What's the worst thing [you|{name}] could be put in charge of?", "The fireworks", "The kitty", "A steamroller"),
        Q("[You're|{name} is] a wizard. What's the only spell [you know|they know]?", "Turn anything beige", "Slightly warmer toast", "Summon a passing duck"),
        Q("What would [you|{name}] name a baby hippo?", "Tiny", "Councillor Mud", "Steve"),
        Q("What would [your|{name}'s] own brand of crisps taste of?", "Sunday roast and secrets", "Mild panic", "Cheese and more cheese"),
        Q("What would [you|{name}] complain about in heaven?", "The harps start too early", "No decent parking", "The clouds need hoovering"),
        Q("[You have|{name} has] a bodyguard. What are they mostly protecting [you|them] from?", "Wasps", "Making small talk", "Themselves"),
        Q("What would [you|{name}] do with a hundred ducks?", "Start a very bad orchestra", "Teach them to queue", "Send them all to one enemy"),
        Q("What's the plot of the film about [your|{name}'s] life?", "One person, one shed, no plan", "A long search for a car in a car park", "Mostly snacks, then a chase"),
        Q("What would [you|{name}] confess to under very mild pressure?", "Eating the last yoghurt", "Never having read the book", "Everything, before being asked"),
        Q("What would [you|{name}] be the patron saint of?", "Lost Tupperware", "People who are nearly there", "Second helpings"),
        Q("What's the first thing [you'd|{name} would] do on the moon?", "Look for the toilet", "Trip over the flag", "Say it's smaller than expected"),
        Q("What would [you|{name}] be doing in the background of a famous painting?", "Eating a pasty", "Asking for directions", "Holding somebody's coat"),
        Q("What's in [your|{name}'s] emergency bunker?", "Forty tins of rice pudding", "A disco ball and no food", "Just a deckchair"),
        Q("What would [you|{name}] teach at university?", "Advanced Faffing", "The History of Gravy", "How to Leave a Party"),
        Q("[You accidentally start|{name} accidentally starts] a secret society. What do the members worship?", "A particularly nice traffic light", "The big spoon", "Elasticated waistbands"),
        Q("What would [you|{name}] do to win back a stolen garden gnome?", "Hold a candlelit vigil", "Go undercover as a gnome", "Pay the ransom in biscuits"),
        Q("What would [your|{name}'s] ringtone be if it was honest?", "A long sigh", "A kettle boiling", "Somebody shouting what?"),
        Q("What would [you|{name}] say to the Queen Bee?", "Do you do deliveries?", "Love the stripes", "Sorry about the picnic"),
        Q("What would go wrong first if [you|{name}] ran an airline?", "The planes would be told to wait", "The pilot would be a volunteer", "Everyone would land in Hull"),
        Q("What's the least useful thing [you'd|{name} would] bring to a jungle?", "An ironing board", "A cheese plant", "A very white shirt"),
        Q("What will [you|{name}] definitely be doing in 500 years?", "Still looking for a parking space", "Telling the same story", "Waiting for a parcel")
    ];

    /// <summary>One or two of these turn up in the second half, answered with a finger.</summary>
    public static readonly Question[] Sketches =
    [
        Q("Draw [your|{name}'s] dream house."), Q("Draw [your|{name}'s] ideal pet."), Q("Draw [your|{name}'s] breakfast."), Q("Draw what's under [your|{name}'s] bed."),
        Q("Draw [yourself|{name}] dancing."), Q("Draw [your|{name}'s] worst nightmare."), Q("Draw [your|{name}'s] dream car."), Q("Draw [yourself|{name}] first thing in the morning."),
        Q("Draw [your|{name}'s] idea of a perfect holiday."), Q("Draw the hat [you|{name}] should always wear."), Q("Draw [yourself|{name}] as a vegetable."), Q("Draw [your|{name}'s] secret invention."),
        Q("Draw [your|{name}'s] family crest."), Q("Draw what [you|{name}] would wear to meet the King."), Q("Draw the statue [you deserve|{name} deserves]."), Q("Draw [yourself|{name}] in 50 years."),
        Q("Draw [your|{name}'s] favourite thing about Christmas."), Q("Draw the monster [you'd|{name} would] be."), Q("Draw [your|{name}'s] last meal on Earth."), Q("Draw what [you|{name}] would buy with a million pounds.")
    ];

    /// <summary>For a valuation. Nothing about age, weight or money.</summary>
    public static readonly Question[] Numbers =
    [
        Q("How many pairs of shoes [do you|does {name}] own?"), Q("How many mugs are there in [your|{name}'s] kitchen?"), Q("How many cups of tea or coffee [do you|does {name}] drink in a week?"),
        Q("How many times [have you|has {name}] moved house?"), Q("How many photos are there on [your|{name}'s] phone?"), Q("How many countries [have you|has {name}] been to?"),
        Q("How many minutes [do you|does {name}] spend in the shower?"), Q("How many coats and jackets [do you|does {name}] own?"), Q("How many biscuits could [you|{name}] eat in one sitting?"),
        Q("How many minutes does it take [you|{name}] to get ready to go out?"), Q("How many remote controls are there in [your|{name}'s] house?"), Q("How many jobs [have you|has {name}] had?"),
        Q("How many plants are there in [your|{name}'s] home, including the dead ones?"), Q("How many birthdays can [you|{name}] remember without checking?"), Q("How many jars are open in [your|{name}'s] fridge right now?"),
        Q("How many seconds could [you|{name}] stand on one leg?"), Q("How many carrier bags [have you|has {name}] got stuffed in a cupboard?"), Q("How many pens [do you|does {name}] own that actually work?"),
        Q("How many hours of telly [do you|does {name}] watch in a week?"), Q("How many pets [have you|has {name}] ever had, goldfish included?"), Q("How many songs could [you|{name}] sing all the words to?"),
        Q("How many unfinished jobs are there around [your|{name}'s] house?"), Q("How many cushions are there on [your|{name}'s] sofa?"), Q("How many miles from where [you were|{name} was] born [do you|do they] live now?"),
        Q("How many pillows [do you|does {name}] sleep with?"), Q("How many alarms [do you|does {name}] set for an early start?"), Q("How many roast potatoes could [you|{name}] eat with one dinner?"),
        Q("How many people are saved in [your|{name}'s] phone?"), Q("How many towels [do you|does {name}] own?"), Q("How many times a week [do you|does {name}] lose something [you|they] had a minute ago?")
    ];

    /// <summary>For a restoration: something true to paint, with no writing on it.</summary>
    public static readonly Question[] Paintings =
    [
        Q("[Your|{name}'s] favourite thing to eat"), Q("The best present [you've|{name} has] ever had"), Q("A job [you've|{name} has] really done"), Q("[Your|{name}'s] worst holiday"),
        Q("Something [you're|{name} is] scared of"), Q("[Your|{name}'s] first car or bike"), Q("The best pet [you've|{name} has] ever had, or wanted"), Q("Something [you've|{name} has] broken"),
        Q("The best place [you've|{name} has] ever been"), Q("Something [you|{name}] collected as a child"), Q("What [you|{name}] wanted to be at seven"), Q("[Your|{name}'s] favourite film"),
        Q("[Your|{name}'s] worst haircut"), Q("Something [you|{name}] can't cook"), Q("The sport [you're|{name} is] worst at"), Q("A time [you|{name}] got in trouble at school"),
        Q("What [you|{name}] did last weekend"), Q("The strangest thing in [your|{name}'s] house"), Q("Something [you|{name}] always [lose|loses]"), Q("Something that makes [you|{name}] cross"),
        Q("[Your|{name}'s] favourite song"), Q("Something [you|{name}] won"), Q("The toy [you|{name}] loved most as a child"), Q("[Your|{name}'s] favourite place to sit"),
        Q("A smell [you|{name}] can't stand"), Q("[Your|{name}'s] hobby, or the one [you|they] gave up"), Q("Something [you|{name}] once got stuck in"), Q("[Your|{name}'s] perfect Sunday")
    ];

    /// <summary>What the museum says when somebody doesn't.</summary>
    public static readonly string[] Guesswork =
    [
        "A potato on its holidays", "Two sheep arguing", "A very tired octopus", "The inside of a hoover", "A trifle, from above", "A horse that has had enough",
        "A map of somewhere damp", "An angry teapot", "A snowman in a hurry", "Somebody's uncle", "A hedge with opinions", "A pigeon in a hat"
    ];

    /// <summary>For a double act, where two people each say which of them it is.</summary>
    public static readonly string[] Pairs =
    [
        "Who would last longer on a desert island?", "Who is more likely to get lost on the way home?", "Who would win in a pillow fight?", "Who tells the longer stories?",
        "Who would be better at running a pub?", "Who is more likely to talk to a pigeon?", "Who would survive longer without their phone?", "Who is the worse singer?",
        "Who would be the better spy?", "Who is more likely to cry at a film?", "Who takes longer to get ready?", "Who would eat something off the floor?",
        "Who is more likely to become famous by accident?", "Who would be first to panic in a lift?", "Who gives the better presents?", "Who is more likely to laugh at the wrong moment?",
        "Who would do better on a quiz show?", "Who is the worse loser?", "Who would make the better king or queen?", "Who is more likely to adopt a goose?",
        "Who would be asked to leave a library?", "Who is the better dancer?", "Who would crash a hot air balloon first?", "Who is more likely to fall asleep at a party?",
        "Who would be the stricter teacher?", "Who is more likely to have a secret biscuit supply?", "Who would escape from a maze first?", "Who is more likely to argue with a satnav?"
    ];

    /// <summary>What the future believes about each of them. Said with total confidence.</summary>
    public static readonly string[] Notes =
    [
        "Found in a skip near Swindon in the year 2391.", "Thought to have been worshipped by geese.", "Used as a doorstop until experts noticed the face.", "Believed to have invented the queue.",
        "On loan from a private collector, who hasn't asked for it back.", "The nose is not original.", "Once ruled Wales, according to a mug.", "Carbon dated to a Tuesday.",
        "Restored by an enthusiastic volunteer.", "Traded in 2210 for two goats and a kettle.", "Historians still can't agree which way up it goes.", "Dug up by a dog, who wanted it back.",
        "The last of its kind, thankfully.", "Please do not feed.", "Insured for nearly nine pounds.", "Recovered from the bottom of a paddling pool.",
        "Two museums turned this down.", "Early humans may have used this to scare crows.", "Said to bring bad luck to accountants.", "Hums slightly at night. Nobody knows why."
    ];
}
