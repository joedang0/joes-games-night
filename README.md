# Joe's Games Night

**[Download the latest version](https://github.com/joedang0/joes-games-night/releases/latest)**

Party games for up to 10 players and a host. The Steam Deck runs them and shows them on the TV, everyone joins on their phone, and the host runs the show from a tablet. No internet is needed, only the same Wi-Fi.

- **The Last Broadcast**, 7 to 10 players: find the murderers before the show ends.
- **The Derby**, 2 to 10 players: ridiculous 3D races, with everyone's selfie on the riders.
- **The Museum of You**, 3 to 10 players: spot the real answer about each person, and fool everyone with your fakes.
- **Two Heads**, 4 to 10 players: a quiz for teams of two, stitched together as two-headed monsters.
- **Pop-up Bingo**, 2 to 10 players: every number bursts out of a paper theatre.
- **Overloaded**, 2 to 10 players: guess which of two daft things is heavier, before the ship tips over.

Pop-up Bingo and Overloaded only ever need one big tap, with no typing and no clock, so they suit every age.

## What you need

- A Steam Deck or a Windows PC, plugged into the TV.
- A phone for each player, and a tablet or spare phone for the host.
- Everything on the same main Wi-Fi. Guest networks often stop devices seeing each other.

## Set up on Windows

1. Download **GamesNight-Windows.zip** from the [latest release](https://github.com/joedang0/joes-games-night/releases/latest).
2. Right-click the zip and choose **Extract All**.
3. Open the extracted folder and double-click **Play Games Night**.
4. If Windows asks about network access, tick **Private networks** and choose **Allow**. Phones can't join without it.

The TV screen opens by itself, in Chrome, Brave or Edge. Press Alt+F4 to stop the game. If Windows warns that it doesn't recognise the app, that's because it isn't signed. Choose **More info**, then **Run anyway**, but only if you downloaded it from this project.

## Set up on a Steam Deck (SteamOS)

1. Hold the power button and choose **Switch to Desktop**.
2. Open the **Discover** store and install **Google Chrome** or **Brave**, if you don't have either.
3. Download **GamesNight-SteamDeck.zip** from the [latest release](https://github.com/joedang0/joes-games-night/releases/latest).
4. In the Downloads folder, right-click the zip and extract it there.
5. Open the extracted **GamesNight-SteamDeck** folder, right-click an empty space and open a terminal there.
6. Type this and press Enter. Steam + X brings up the keyboard.

   ```bash
   bash start-games-night.sh
   ```

The TV screen opens by itself. Press Alt+F4 to stop the game, or close it from the terminal window.

**Plug the TV in before you start the game.** It sets the TV to 1080p so there are no black bars, and turns the Deck's own screen off while you play. Everything goes back to how it was when the game closes.

## If something goes wrong

- **Phones can't open the page:** check they're on the same Wi-Fi as the Deck or PC, not mobile data or a guest network. On Windows, also check the firewall allows Games Night on private networks, and that Windows has your Wi-Fi set as a private network.
- **The QR code shows the wrong address:** this can happen if a VPN is on. Turn it off and start the game again.
- **It says the game couldn't start:** it's probably already running. Close it, or restart the computer.
- **"Please stand by" when it starts:** the game was closed partway through last time. Open the address on the TV on your tablet, enter the PIN, then choose **Carry on** or **Delete it and start afresh**.
- **Black bars on the TV (Steam Deck):** use Desktop Mode, and plug the TV in before starting the game. If the bars go all the way round, set the TV's own picture size to **Just Scan**, **Screen Fit** or **16:9**.
- **The Deck's screen stays off:** unplug the TV and it should come back. To leave both screens alone next time, start the game with `HAUNTING_KEEP_DISPLAY=1 bash start-games-night.sh`.
- **No sound:** press `M` in case it's muted, and check the sound is going to the TV.

## Starting the night

1. Players scan the QR code on the TV, type their name and take a selfie.
2. The host opens the address on the TV with `/host` on the end, and enters the PIN shown on the TV. Each PIN works once, and only one tablet can be host at a time.
3. The host picks a game on the tablet. It shows what to read aloud, and one big button moves things on.
4. To change game, choose **Quit to the main menu** from Options. Nobody has to join again.

**Hard to read?** Tap **Big & simple screen** on the phone, at the top before a game or at the bottom during one. The text and buttons get bigger, and the extras disappear. The host can do it for somebody with **Manage** next to their name, or for everyone from **Options**. It stays on for every game.

**First time playing?** Pick a game on the tablet and choose its practice underneath: a practice round, race, visit or experiment. Each one explains itself on the TV and phones, and nothing counts.

You can run a practice before anyone has joined, to show people how a game works. Made-up players fill the empty seats, then leave when it ends. They never appear in a real game.

## The Last Broadcast

### First time playing?

Choose **Play a practice round** in the lobby. It takes everyone through one short day and night on the real screens, with an explanation at each step. It doesn't count towards anything, and everyone gets a new role for the real show.

### Challenges

There are nine, and each game draws a random mix, starting with the ones you've played least. Pass the Bomb and Ten Seconds wait for you: read out the rules, then press the button to begin. Your tablet shows when the bomb will go off, so keep it to yourself.

Casting Call asks everyone for a second selfie. Those photos are deleted when you go back to the lobby.

### Your extra buttons

- **Make a phone ring**, once in each debate: the dead host calls a random player with a tip, a bribe, a threat or nothing at all.
- **Use the lie detector**, once per game from day 2: the room agrees on one person, who answers three questions.
- **Show secrets** also shows you what the caller said.
- **End the show now**, during the finale: goes straight to the credits if the room can't agree to stop.

### Choosing the murderers

The game normally picks one to three murderers at random, and never says how many. To decide for yourself, press **Choose the murderers** under the game buttons before you start. Pick up to three people, or just how many there should be. Only your tablet shows it, and it lasts for one game.

## The Derby

One race, first over the line wins, then on to the next track. With fewer than six players, the game adds some riders of its own.

Before each race, everyone picks their ride, hat and victory dance on their phone, and keeps them until they change them. Anyone who doesn't choose gets something at random.

There are ten tracks, and each gets a turn before any comes round again. The middle of a track is shuffled every time. Everybody has the same chance, whatever they're riding.

- **Pick a track** while the riders are lining up, or leave it to the game.
- **Turn the music off** or on at any time, here or on the main menu. It applies to every game. Every track has its own tune, which speeds up on the home straight.
- **Release the geese**, once per race: they attack one to three riders at random.

If the TV struggles to keep up, the picture gets softer by itself to stay smooth.

## The Museum of You

It's the year 2526, and everyone is an exhibit with the wrong labels.

1. Everyone writes one true answer about themselves and two fakes about other people.
2. Each person goes on show in turn. They read out every answer as if it's true, while the others ask awkward questions. Press **Start the guessing** when you've heard enough, and everyone picks the one they think is real.
3. The fakes come down one at a time, showing who wrote them and who fell for them. Then the real answer is revealed.
4. After everyone has had a turn, a second half has dafter questions, some drawing, and double points.
5. The museum unveils a statue of each person, based on the fakes people believed.

You score 100 for spotting the truth and 50 for each person your fake fools. The person on show scores 50 for each correct guess, but nothing if everyone gets it right. The second half doubles all of these.

With 4 or more players, each half also has a **mystery exhibit**: a real answer with no name on it, and everyone guesses whose it is. Whoever wrote it is told in secret, and picks somebody else so nobody suspects them. It scores the same way.

Some rounds work differently:

- **The Forgery:** everybody draws the same person from memory, while that person draws themselves. Then you all guess which is the real self-portrait. It scores like any other exhibit.
- **The Double Act** (4 or more players): two people secretly answer a question such as "Who would last longer on a desert island?". They score 100 each if they agree, and everyone else scores 100 for guessing whether they will. The second half doubles this too.
- **The Valuation:** guess a number about somebody, such as how many mugs they own. The nearest scores 100, or 200 for getting it spot on. The person it's about scores 50 if nobody does.
- **Botched Restoration** (4 or more players): at half time, everyone paints something true about themselves. Somebody else says what they think it is, and a third person repaints it from those words alone. Everyone votes for the worst one, and the two people who ruined each painting score 50 for every vote. It adds about five minutes, so use **Skip the restoration** if time is short.
- **The Museum Heist:** just before the statues, everyone secretly picks someone to rob of 300 points. If two or more people pick the same person, they bump into each other and get nothing.

Every game has a valuation, a restoration and the heist. With 8 or more players you also get a forgery and a double act, and smaller groups get one of them, taking turns from game to game.

There are 150 questions, 28 for the double act, 30 numbers to guess and 28 things to paint, and none come back until the rest have been used.

- **Take down** removes anything you'd rather not have on the TV. You see every answer before the room does.
- **Skip this exhibit** (or **Skip the heist**) moves on without scoring.
- **Show secrets** shows who wrote what, and which answer is real.

## Two Heads

The Doctor has sewn everyone into pairs, and only the cleverest monster gets brought to life. Right answers earn volts. With an odd number of players, one team has three.

1. **Split Brain:** one phone has the question and the other has the answers, so you have to talk.
2. **Average Intelligence:** you each guess a number, and your team's answer is the average.
3. **Tongue-Tied:** describe words to your partner without the banned ones. Rivals can see the card, and buzz if you slip up.
4. **Trust Your Other Half:** you see the topic, and bet on your partner knowing the answer. A wrong answer loses the bet.
5. **Great Minds:** no talking. You only score if you're both right.
6. **Crossed Wires:** you choose the topic another team has to face.
7. **It's Alive!:** quick true or false. A wrong answer, or three right in a row, passes it to your partner.

Before the first round, you can shuffle the teams or swap people on the tablet. During the game, the tablet shows every question with its answer. You can skip one, or add and take off volts if you disagree with the game.

Used questions don't come back until the rest have been played.

## Pop-up Bingo

Everyone gets a card of nine numbers on their phone, and you're the bingo caller.

1. Read out the rhyme on your tablet, then press **Pull the lever**. The number pops up on the TV.
2. Anyone with that number taps it. It keeps glowing until they do, so nobody misses out.
3. Three in a row, across or down, wins the line. After that, you play on for the full house.
4. Now and then Logan runs off with the ball, and everyone gets to tap any number they like.

There are three cards. A tap scores 10, a line 100 and a full house 200, and the last card's prizes are doubled. If a winner hasn't noticed, press **Shout it for them**.

## Overloaded

Two cranes hang two ridiculous things over a ship. Everyone taps the side they think is heavier, and can change their mind until you press **Drop them!**. The ship tips towards the heavier one, and anyone on the wrong side goes flying.

About half the loads come with a twist:

- **Three Cranes:** pick the heaviest of three.
- **The Smuggler:** one player secretly sees the answer and tells everyone which to pick. They might be lying. They score 100 for each person who gets it wrong, up to 300.
- **Man Overboard:** three quick loads in a row. Get one wrong and you're in the sea until it's over. Whoever is still aboard at the end shares 300 points.

There are 12 loads, usually worth 100 each. The last asks how many of something it would take to balance the ship, and scores 200. **Swap this load** gives you a different pair, and your tablet always shows the answer.

## Good to know

With a keyboard attached, `H` shows the host PIN on the TV and `M` mutes the sound. The host can also change the TV's volume from the tablet.

If the game stops part-way, start it again and choose "Carry on" on the tablet. Selfies are deleted when the host ends the session from Options.

## Credits

Music by Kevin MacLeod ([incompetech.com](https://incompetech.com)), licensed under [Creative Commons: By Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Recorded sound effects by [Kenney](https://kenney.nl). Every tune is listed in [CREDITS.txt](src/TheHaunting/wwwroot/music/CREDITS.txt), and on the tablet under **Options**. Keep those credits if you share the games.

## Changing the game

You'll need the [.NET 10 SDK](https://dotnet.microsoft.com/download). To run it from the code:

```powershell
dotnet run --project src/TheHaunting
```

The TV screen is at `http://localhost:8080/tv/`.

To build both zips into the `publish` folder, on Windows:

```powershell
.\deploy\publish.ps1
```

To run the tests:

```powershell
dotnet test tests/TheHaunting.Tests
```

## Adding a story

Each story is one file: `src/TheHaunting/Content/episodes/<name>/episode.json`. Copy an existing one and change the words. The tests check that nothing is missing.

- `words` is what the story calls things. Write `{caller}` or `{guard}` in a line and the game swaps in the right word.
- `speech` is how the caller sounds on the phone.
- `twist` is the story's extra rule: `crown`, `cabins`, `circle` or leave it out.
- Its colours are in `wwwroot/shared/base.css` and its backdrop is in `wwwroot/tv/scenes.js`.
