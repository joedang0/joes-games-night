# The Last Broadcast

A party game for 7 to 10 players and a host. The Steam Deck runs it and shows it on the TV, everyone plays on their phone, and the host runs the show from a tablet. No internet is needed, only the same Wi-Fi.

## Setting up the Steam Deck

1. On the PC, build the package:

   ```powershell
   .\deploy\publish.ps1
   ```

2. Copy `publish\TheLastBroadcast` to the Deck, for example on a USB stick.
3. On the Deck, switch to Desktop Mode and install Google Chrome from the Discover store.
4. Open Konsole in the copied folder and run `bash start-last-broadcast.sh`. The TV screen opens by itself. Close it with Alt+F4 to stop the game.

Everything has to be on the main Wi-Fi. Guest networks often stop devices seeing each other.

## Playing

1. Players scan the QR code on the TV, type their name and take a selfie.
2. The host opens the address on the TV with `/host` on the end, and enters the PIN shown on the TV.
3. The tablet shows what to read aloud, and one big button moves the show on.

### First time playing?

Choose **Play a practice round** in the lobby, with 4 or more players. It takes everyone through one short day and night on the real screens, with an explanation at each step. It doesn't count towards anything, and everyone gets a new role for the real show.

### Challenges

There are nine, and each game draws a random mix, starting with the ones you've played least. Pass the Bomb and Ten Seconds to Air wait for you: read out the rules, then press the button to begin. Your tablet shows when the bomb will go off, so keep it to yourself.

Casting Call asks everyone for a second selfie. Those photos are deleted when you go back to the lobby.

### Your extra buttons

- **Make a phone ring**, once in each debate: Monty calls a random player with a tip, a bribe, a threat or nothing at all.
- **Use the lie detector**, once per game from day 2: the room agrees on one person, who answers three questions.
- **Show secrets** also shows you what Monty said.

With a keyboard attached, `H` shows the host PIN on the TV and `M` mutes the sound.

If the game stops part-way, start it again and choose "Carry on" on the tablet. Selfies are deleted when the host ends the session from Options.

## Trying it on a PC

```powershell
dotnet run --project src/TheHaunting
```

The TV screen is at `http://localhost:8080/tv/`.

## Adding a story

Each story is one file: `src/TheHaunting/Content/episodes/<name>/episode.json`. Copy the existing one and change the words. The tests check that nothing is missing:

```powershell
dotnet test tests/TheHaunting.Tests
```
