# Four Mages online

Up to four people play the dungeon together. The computer plays the empty places, and takes over for whoever leaves. Start the scene `Lobby`, or "Four Mages: the dungeon" in the hub.

## How it works

Every computer works out the whole fight by itself, from the same seed and the same commands. Only the commands of people travel. The friends of the computer and the skeletons cost no network at all.

1. A guest sends what its player does to the host, 50 times a second. Presses are sent again until the host has them.
2. The host never waits. Each step it takes what has arrived, plays the step, and sends everybody what was in it.
3. A guest plays those steps in order, and keeps one to ten in hand, depending on how even the connection is.
4. Every 25 steps the host sends a checksum along. A guest that differs, comes in later, or was away for more than ten seconds gets the whole fight (about 60 KB).

A lost connection is only noticed after 30 seconds. So every guest shows a random number at the door (`ReturnKey`, kept on their computer, only the host sees it). When the same number comes in again, the host frees the old place at once. Two games on one computer therefore need different `-fmProfile` values, or the second takes the place of the first.

Coming back can fail the first time: the service refuses a player who asks the same thing twice in a second (error 16429), or the host does not answer yet. The game then waits three seconds and tries again by itself, three times in all, and the lobby says so (`ConnectionTries`, numbers in `OnlineConfig`). A full party, a wrong code or another version is refused at once. Every failed try is in the log with its reason. The services also start the connection again by themselves after a failed start, in the middle of cleaning up. `SessionNetwork` gives each session one start, so that they cannot get in the way of the next try. The refused start leaves one red `Joining network failed` in the log for each failed try. That is harmless.

| Part | Where |
|---|---|
| Steps, save and load of a fight, checksum | `Scripts/Steps` |
| Order of the steps between computers | `Online/Scripts/Steps` |
| Who is in the party, start and end of a run | `Online/Scripts/Party/PartyRoom.cs` |
| Unity Relay, sign-in without a name, errors | `Online/Scripts/Network` |
| The lobby screen | `Online/Scripts/Lobby`, `Online/UI` |

## Rules for everybody who changes the fight

Break one of these and the computers drift apart. The checksum repairs it, but players see things jump.

- No `Time`, no `UnityEngine.Random` and no static state in rules. Use the seconds that `Tick` gives and the random of the fight.
- No loop over a `Dictionary` or `HashSet` in rules: the order is not the same everywhere.
- A player changes the fight through `MageCommand` and nothing else. A new field also goes into `CommandCodec`; a test fails when you forget.
- Level and talents travel with the class of a player. The host fills in the whole party at the start of a run, also the classes of the computer, and that stays as it is until the end. Rules never read the save of this computer.
- Views, HUD, sound and debug buttons look at the fight and never change it.

## Make a build that can go online

The cloud project is not in this repository. Link your own in Project Settings, Services, and make an environment called `playtest` in Unity Cloud. Without it the game runs, and the lobby says that online play is not set up. Everybody needs the same build: the host turns other builds away.

## Test with two games on one computer

```
FourMages.exe -fmHost -fmStart 2 -fmPlay -fmSilent
FourMages.exe -fmJoin -fmProfile b -fmPlay -fmSilent
```

Look at both windows: each one follows its own hero and not that of the host.

`-fmHost` and `-fmJoin` need no internet. `-fmPlay` lets a pilot play and saves no experience, `-fmLevel 3` sets the level (without it a mage counts as new and begins the first floor with fire only), `-fmLag 80` makes each message 80 to 120 milliseconds late and loses one in twenty. `-fmFail 1` lets the first try of a guest fail, to see it try again. All options are in `OnlineFlags.cs`.
