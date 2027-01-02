# Four Mages: where it stands

State of 2 January 2027. This page holds only what is true now. Replace lines, do not add a history: git has that. What a task still needs is in the task list, not here.

## Goal

One test version that the owner, the second tester and two computer friends play together, from the start of the dungeon to the first boss, with a lobby. An independent reviewer should rate the art at about 90 of 100. The whole way got 79 and then, from a stricter reviewer, 77. Scores of different reviewers do not compare; side by side, playtest 9 beat the round before it in 8 of 8 pictures. The seven points that are left are in the task list.

## The game now

- Three dungeon floors with connected rooms, and the boss. Mages and a warrior, 22 plain and 18 secret spells, combos, a team-up spell, upgrades during a run, levels 1 to 4 with six talents.
- Alone, or online with a party code. Keyboard and controller. The old arena is a second card in the hub.
- Public: [playtest 9](https://github.com/joelnl74/unity-concept-games/releases/tag/four-mages-playtest-9), commit 52a84387. Older versions cannot join it.
- Every ordinary room has a landmark, and light on the floor belongs to a window. The party takes the stairs together.
- Ready on other branches, for the version after it: computer friends that choose a class, a blink for the mage and hidden spells. Then the gold frame interface, a tutorial and a test room. The task list has the order.
- Playtest 9 was won online by two computer-played windows on one PC, over the real connection, without getting out of step.
- Never tested: two homes, three or four people, a real controller, a real Steam Deck, a slow PC, the sound by ear, the difficulty with people.

## Left from the last art review

For the task READ, worst first. All seven are in the game, not in the drawings.

1. The game is darker than its own reference art, so enemies sink into the floor. Open floor measures 22 to 38 of 255 in the game and 57 to 64 in the reference; the drawings themselves are 39 in the middle, so the light darkens them. Raise the violet base light until open floor goes towards 55. Enemies and heroes stay clearly brighter than the floor, also in corridors. Lamps and windows stay accents. If that washes out the colours, the art thread draws the floors lighter. Details: `Art/WardStyleA/v2/HANDOVER.md` on the art branch.
2. Spells pile up on the hero. A new reaction quickly fades older effects on the ground to about 30%.
3. Braziers and skeletons show between the keys. One dark plate behind the whole bar.
4. The name of a reaction covers the fight. Move it under the top edge.
5. The party panel hides the left corner. Fade it while something important is behind it.
6. The boss is burnt out in one place and dull in another. Limit the light on him both ways.
7. Small rooms at the lower edge show half a picture of darkness. Keep the camera further inside the floor.

## Decided

- A party is always four. The computer plays the empty places, with the classes that the players did not bring ([FRIENDS](../FRIENDS.md)).
- A descent through connected rooms and floors, no arena waves. Easy on purpose: it is the first level.
- An online party goes to the next floor together.
- Gothic pixel art, Style A. The characters look good: ask before redrawing one. Keep casting movements simple.
- The mage is for skill: secret spells are strong, and a player is never told about them. The screen names only what you have made. The warrior needs less and hits harder by default. Every press, for developers: [HIDDEN_SPELLS](../HIDDEN_SPELLS.md).
- Red on the floor means one thing: an attack that is about to land.
- Builds come regularly and do not wait for final art, mechanics or playtests. Merge one finished task at a time, as soon as its tests pass. What is not finished moves to the next build.
- New test versions may be published and posted in Discord without asking each time.
- Buy nothing. Use what is left of the drawing plan. Online stays on the free service, no new accounts.
- Art from elsewhere needs an open licence, or the line "replace later" in [ART_SOURCES](../ART_SOURCES.md).
- No pull request into `main` until the owner asks.
- Later, chosen: a test room for developers with every spell (the list is `SpellGuide.All`), and a small tutorial. Holy, dark and summoner magic come with specialisations.
- Later, not chosen yet: random rooms, permanent unlocks, tank, archer, more floors.

## Build and test

Use your own clone for the Unity Editor: two Editors cannot open one folder. The scripts are in `Docs/FourMages/tools`; they arrive with art round 13.

| Step | How | Time |
|---|---|---|
| Open | Unity 6000.7.1f1. Add `com.unity.pipeline` to your clone only, do not commit it | |
| Compile and all tests | `game.sh compile`, then `game.sh test`. All must pass, 223 on 2 January | 2 minutes with the line below, over 10 without |
| Start the Editor fast | `Unity.exe -batchmode -releaseCodeOptimization -projectPath ... -logFile ...` | |
| Choose class and floor | `game.sh run ChooseClass.cs Cls.W` or `Cls.M`, then `game.sh run OpenDungeon.cs OpenN.Go` | seconds |
| Play all floors, with pictures | `LIMIT=400 game.sh play Floor.AllL`, only the boss: `Floor.BossShots` | about 2 minutes |
| Every new spell, and every landmark room calm and in a fight | `LIMIT=200 game.sh play Floor.Marks` | under 2 minutes |
| Two heroes press the boss into every corner | `game.sh run PressBoss.cs BossWall.Go`. A jump inside the room is fine, a place outside it is not | seconds |
| 20 fights with both players down | `game.sh run SimulatedFights.cs Sim.Go` | |
| Online, two to four windows | `/mages-online-test`, flags in [ONLINE](../ONLINE.md) | |

Look at the pictures: passed tests do not show a hero behind a wall.

A public build uses the profile `Assets/Games/FourMages/BuildProfiles/FourMages-Windows`. Before it: check that your clone is linked to the cloud project, and that the scene `Lobby` is first. After it: remove the Windows user name from the files, unpack the zip in an empty folder and start that one.

## Traps

- A test build from a fresh clone stands still or opens the wrong screen: switch on `Run In Background`, and give the scenes by name with `Lobby` first, because the scene list of the profile was not used from a script. Two online tests at the same time need another `directPort` in `OnlineConfig`.
- `git checkout -- ProjectSettings` removes the cloud link. The build then works, but cannot go online, without any message.
- Never commit what Unity changes by itself: `Packages`, `ProjectSettings`, `Assets/Shared/ConceptURP.asset`, `Assets/UniversalRenderPipelineGlobalSettings.asset`.
- A map can have pockets nobody can leave. `WalkGrid` closes them; still play a whole run.
- Move somebody with `Arena.Push`, never with one large step through `KeepInside`: the closest free place can be on the far side of a wall. That is how the boss got out of its room in playtest 8.
- Players can push the boss out of Bell court through its open doorways. He can still be hit and walks back when they step away. Keeping him in his court would be a new rule.
- When several bodies press the boss at once, he can still move up to 3.6 metres in one step, inside his room. It was the same before and may look like a jump. Nobody has looked at it in the game yet.
- The maps still have strips too narrow for a hero. Nobody can be pushed into them now, but they are open.
- A prop you remove from a floor leaves an empty place in the lists of its `RoomView`, and that gives an error every frame. Clear it.
- C# files that arrive while the Editor starts are not compiled. Restart it. Keep it muted, it plays through the speakers.
- In an Editor script, open the scene first. Assets held only by a local variable are unloaded.
- Never change the shared PanelSettings while playing: it is saved.
- A picture with the name of an existing one replaces it silently. A sheet wider than 2048 pixels gets blurred unless its `maxTextureSize` is larger.
- Short effects are over before a picture at triple speed is taken. Play the effect alone.
- To bring a hero to the front, move its SortingGroup, not its parts.
- The scene has two `ParticleStage` objects. Use `BattleEffectsView.particles`.
- From art round 13 on, enemies use `Art/LitFigure.shader`, which limits how dark and bright they get. Heroes are not lit at all.
- The source package of the floors is not in the repository, because its licence is unknown. A fresh PC cannot rebuild the floors.
