# Games Night

Party games for up to 10 players and a host. The Steam Deck runs them and shows them on the TV, everyone joins on their phone, and the host runs the show from a tablet. No internet is needed, only the same Wi-Fi.

- **The Last Broadcast**, 7 to 10 players: find the murderers before the show ends.
- **The Derby**, 2 to 10 players: ridiculous 3D races, with everyone's selfie on the riders.

## Setting up the Steam Deck

1. On the PC, build the package:

   ```powershell
   .\deploy\publish.ps1
   ```

2. Copy `publish\TheLastBroadcast` to the Deck, for example on a USB stick.
3. On the Deck, switch to Desktop Mode and install Google Chrome from the Discover store.
4. Open Konsole in the copied folder and run `bash start-last-broadcast.sh`. The TV screen opens by itself. Close it with Alt+F4 to stop the game.

Everything has to be on the main Wi-Fi. Guest networks often stop devices seeing each other.

## Starting the night

1. Players scan the QR code on the TV, type their name and take a selfie.
2. The host opens the address on the TV with `/host` on the end, and enters the PIN shown on the TV. Each PIN works once, and only one tablet can be host at a time.
3. The host picks a game on the tablet. It shows what to read aloud, and one big button moves things on.
4. To change game, choose **Quit to the main menu** from Options. Nobody has to join again.

## The Last Broadcast

### First time playing?

Choose **Play a practice round** in the lobby, with 4 or more players. It takes everyone through one short day and night on the real screens, with an explanation at each step. It doesn't count towards anything, and everyone gets a new role for the real show.

### Challenges

There are nine, and each game draws a random mix, starting with the ones you've played least. Pass the Bomb and Ten Seconds wait for you: read out the rules, then press the button to begin. Your tablet shows when the bomb will go off, so keep it to yourself.

Casting Call asks everyone for a second selfie. Those photos are deleted when you go back to the lobby.

### Your extra buttons

- **Make a phone ring**, once in each debate: the dead host calls a random player with a tip, a bribe, a threat or nothing at all.
- **Use the lie detector**, once per game from day 2: the room agrees on one person, who answers three questions.
- **Show secrets** also shows you what the caller said.

## The Derby

One race, first over the line wins, then on to the next track. With fewer than six players, the game adds some riders of its own.

Before each race, everyone picks their ride, hat and victory dance on their phone, and keeps them until they change them. Anyone who doesn't choose gets something at random.

There are ten tracks, and each gets a turn before any comes round again. The middle of a track is shuffled every time. Everybody has the same chance, whatever they're riding.

- **Pick a track** while the riders are lining up, or leave it to the game.
- **Turn the music off** or on at any time, here or on the main menu. It applies to both. Every track has its own tune, which speeds up near the finish.
- **Release the geese**, once per race: they attack one to three riders at random.

If the TV struggles to keep up, the picture gets softer by itself to stay smooth.

## Good to know

With a keyboard attached, `H` shows the host PIN on the TV and `M` mutes the sound. The host can also change the TV's volume from the tablet.

If the game stops part-way, start it again and choose "Carry on" on the tablet. Selfies are deleted when the host ends the session from Options.

## Trying it on a PC

```powershell
dotnet run --project src/TheHaunting
```

The TV screen is at `http://localhost:8080/tv/`.

## Adding a story

Each story is one file: `src/TheHaunting/Content/episodes/<name>/episode.json`. Copy an existing one and change the words. The tests check that nothing is missing.

- `words` is what the story calls things. Write `{caller}` or `{guard}` in a line and the game swaps in the right word.
- `speech` is how the caller sounds on the phone.
- `twist` is the story's extra rule: `crown`, `cabins`, `circle` or leave it out.
- Its colours are in `wwwroot/shared/base.css` and its backdrop is in `wwwroot/tv/scenes.js`.


```powershell
dotnet test tests/TheHaunting.Tests
```
