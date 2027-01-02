# Four Mages: where it stands

State of 3 January 2027. This page holds only what is true now. Replace lines, do not add a history: git has that. What a task still needs is in the task list, not here.

## Goal

One test version that the owner, the second tester and two computer friends play together, from the start of the dungeon to the first boss, with a lobby. An independent reviewer should rate the art at about 90 of 100. The whole way got 79 and then, from a stricter reviewer, 77. Scores of different reviewers do not compare; side by side, playtest 9 beat the round before it in 8 of 8 pictures. The seven points it left are repaired, see below.

## The game now

- Three dungeon floors with connected rooms, and the boss. Mages and a warrior, 22 plain and 18 secret spells, combos, a team-up spell, upgrades during a run, levels 1 to 4 with six talents.
- Alone, or online with a party code. Keyboard and controller. The old arena is a second card in the hub.
- Public: [playtest 19](https://github.com/joelnl74/unity-concept-games/releases/tag/four-mages-playtest-19), commit ce778ef7. Older versions cannot join it.
- New in playtest 11: the brighter dungeon (READ, pull request 7) and round 1 of the redrawn spells (EFFECTS, copied from 67886991).
- New in playtest 12: fights that are easier to read (READ, pull request 8) and all spells redrawn (EFFECTS, copied from 566399a8). Only looks changed. It was won online by two computer-played windows on one PC, over the real connection, never out of step.
- Every ordinary room has a landmark, and light on the floor belongs to a window. The party takes the stairs together.
- New in playtest 10: computer friends that choose a class, the blink of the mage and hidden spells, calmer pictures in the floors, and coming back at once after a lost connection. The warrior hits a quarter to a third harder. Next: a tutorial and a test room. The task list has the order.
- Playtest 10 was won online by two computer-played windows on one PC, over the real connection, without getting out of step. A guest who was closed by force came back in 3 of 3 cases, once only at the second try. With four windows and a direct connection it was won in all four full runs, never out of step: also with 80 ms delay, with guests who left or were cut off and came back, and with four warriors. Four warriors took 573 s, the other three runs 212 to 243 s.
- New in playtest 13: eleven redrawn figures (MODELS, copied from dc75c140), the gold frame around every panel (HUD, pull request 10), and a guest who comes back tries up to three times by itself (NET4, pull request 12). The rules of the fight did not change. 251 tests pass. It was won online by a computer-played mage and warrior on one PC, over the real connection, never out of step.
- The second try before that, over the real connection: one full run won, eight ordinary returns, and five returns with the first one or two tries made to fail (`-fmFail 1`), never out of step. A full party and a wrong code are refused at once. The full party was tested over a direct connection only.
- New figures: put the strips of the mages in `Art/FourMages/mages` and run its `build.py`; the warrior has `Art/FourMages/warrior/build.py`. Three numbers belong to the pictures: `WandTip.cs`, `handHeight` in `WarriorLook`, `markHeight` in `LookConfig`.
- Small fault, older than playtest 13: an archer turns away right after shooting, so the arrow leaves from its back.
- New in playtest 14: everybody picks their own upgrade, one new upgrade per element, three ways of fighting in the same rooms, and a new mage gets the elements one by one (REWARDS, pull requests 11, 13, 14 and 15). The abbey rooms are redrawn with moving water and calmer walls behind them, and the boss has a dark crack instead of a flame (LOOK and MODELS, project-thread-look at 128c51bd). 314 tests pass; a full run as mage took 314 s, as warrior 254 s, both without a fall.
- A test mage online without `-fmLevel 3` begins with fire only.
- New in playtest 16: OBJECTS on floors 1 and 2, see `ROOM_OBJECTS.md`. Repaired: the zone that calls the guards of the Bell hall ended before its north wall, so the party could come to a closed stair without a fight; `Stair_WithoutMeetingItsGuards_CannotBeReached` checks every floor. 328 tests pass, full runs won as mage and as warrior, and one online.
- New in playtest 17: the benches at the organ seen from behind (OBJECTS) and the boss room with depth (DEPTH), as a try-out. The owner leaves it to the reviewers, and both chose the new room. To take it out, revert the one commit "the boss room gets depth" (4a8ecdb).
- New in playtest 19: the gates of the boss room and the tomb at the front wall (DEPTH, pull request 19). Both change the rules online, so older versions cannot join. 366 tests pass. Won online over the real connection, never out of step: once with a guest who was closed during the fight with the boss and came back, once with a guest who never walked.
- The gates shut when the fight with the boss begins (`RoomDoors`, `ClosedRoom`). The second tester said yes, the owner can still say no. The switch is `shutsDoors` on the last fight in `DrownedWorks.asset`; the whole change is the merge of `claude/mages-boss-doors`. Players outside get 10 seconds (`gatherSeconds`), friends of the computer 3; who is then set down inside cannot be hurt for 2 (`setDownSafeSeconds`, all in `SwarmConfig`). Measured with `Runs.Doors()` in `PartyRuns.cs`, 480 runs: the boss does not get harder. Without the gates it left its room in 145 of 239 fights, with them in none.
- The picture of the gates is a simple one from `tools/rooms/gates.py`, in the prefab `BellCourtGates`; the scene does not know it. The real picture comes after SIGNS.
- Film of the game: `PlayThrough.cs` records pictures and sound (`Video`), and `UnityEditor.Media.MediaEncoder` makes an mp4 of them. Do not film the pilot of a build (`-fmPlay`): its mage casts every secret spell.
- New in playtest 18: floor 3 of OBJECTS (it changes the floor map, so the rules online too) and the pause menu with only a controller. On the page with spells only B goes back, A does nothing. The perspective floor of the boss room (PR 17) is rejected by the second tester: only the floors had it and the rest did not. Floors 1 and 2 with depth (PR 18) wait for a yes of the owner or the second tester.
- `Assets/Shared/Scripts/ConceptMenus.cs` has one small change of ours (`NameResumeButton`). On the Orangutan branch that file is gone: the shared menus moved to UI Toolkit there (`PauseMenu.cs`, `Input/PromptDevice.cs`, `UI/KeyText.cs`). When both games come together git reports "changed here, deleted there": then take their menu and look again at how our game names the button. Do not copy their Shared folder before that.
- Also new in playtest 17: a Steam Deck always shows its own buttons (`PadButtons.ShownFor`). A touch of its screen or trackpads counts as a mouse, and the names then switched to keys; the second tester found it on a real Deck. The repair is not tested on a real one yet.
- `Step_WithTheWholeSwarm_StaysFarBelowOneFrame` measures the slowest step and depends on how busy the PC is: the same code passed and failed within minutes, with other Unity Editors open. Try it again alone before you look for a cause, but do not raise the limit.
- New in playtest 15: the lobby works with only a controller. A on a field opens a letter picker (`LetterPickerView`, `TypedText`; the rows of letters are in `LobbyTexts`, all equally long because a controller skips a shorter row). Something is always selected (`LobbyView.KeepFocus`), and the D-pad works there (`PadMenu.Prepare`). 325 tests pass. Tested with a simulated controller at 1920 x 1080 and 1280 x 800, and online. **Not tested with a real controller or a Steam Deck.**
- Test option `-fmPad`: `-fmRelayHost` and `-fmRelayJoin` then go through the lobby with a controller that does not exist (`PadPilot`). The guest types a name, tries a wrong code and then the right one.
- A game with any `-fm` option neither reads nor changes the saved name and class (since playtest 16). Two games on one PC: Unity switches off the controller of the window that is not in front, so `PadPilot` ignores the focus.
- Also new in playtest 15: redrawn skeleton, runner, bomber and warrior (FIGURES, copied from d2ac6a8 of project-thread-figures-b2). Still weak: the flying cape of the warrior is stiff, the skeleton is stiff from the front, and the bomb lies there whole after the explosion.
- Next: SIGNS, when the owner starts that thread. `NorthWalk.unity` is free for it; the order is in [THREADS](THREADS.md).
- The repairs for a controller and a Steam Deck (the lobby in playtest 15, the names of the buttons in 17, the pause menu in 18) were tried only on a PC with a simulated controller. Both faults came from real ones, and nobody has confirmed the repairs there yet.
- Never tested: levels saved by an older build in playtest 10 to 19 (the code that saves them did not change), three or four people, a slow PC, the sound by ear, the difficulty with people.

## How a crowded fight stays readable

The seven points of the last art review are in the game since READ. Where to change each:

| What | Where |
|---|---|
| Brightness of the floor, enemies, heroes and boss, and the limits of the light on the boss | [STYLE](../STYLE.md), under brightness; measure with `tools/Brightness.cs` |
| A new spell fades older ones on the floor to 30%, and they stay faint | `UnderNewer` in `LookConfig`, rule in `GroundLayers` |
| The keys and the party list fade while a warning, an enemy or a hero is behind them | `KeysArea`, `PartyArea` and `PanelHoldSeconds` in `LookConfig`, rule in `Coverage`. Move a panel, and its area has to move too |
| One dark plate with the gold frame behind all keys, the name of a reaction under the top edge | `BattleHud.uss` |
| Panels use `HudFrame.png`, one line of text uses `HudKeyCap.png`. The name of the boss lies in its bar | `BattleHud.uss`, `SpellsPage.uss` |
| The end screen and the page with your spells take the panels of the fight away | `hud--over` and `hud--page` in `BattleHud.uss`, set in `BattleHudView` |
| The picture shows at most 5 m of darkness below the lowest floor | `BelowFloor` in `LookConfig`, rule in `FloorFrame` |
| The picture moves up to show something tall on a wall whole, now the gate in the Sluice hall, and the second storey of the boss room | `Sights` of the room in `NorthWalk.unity` |

## Decided

- A party is always four. The computer plays the empty places, with the classes that the players did not bring ([FRIENDS](../FRIENDS.md)).
- A descent through connected rooms and floors, no arena waves. Easy on purpose: it is the first level.
- An online party goes to the next floor together.
- Gothic pixel art, Style A. Every figure reaches at least 90 of 100 against our own reference sheets in `Art/WardStyleA/references`, judged by an independent reviewer (two until 2 January; see "When reviewers run" in [THREADS](THREADS.md)). None is at 90 yet. Playtest 13 has figures of 71 to 84. Playtest 15 has new drawings of four of them, scored by two reviewers: warrior 82 and 82, bomber 80 and 78, skeleton 78 and 76, runner 73 and 80. Playtest 9 stood at: heroes 76 (mages about 82, knight about 61), boss 68, rooms and light 66, enemies 63, spells 59. Older scores answered another question and must not be compared. The task MODELS redraws them, and the owner sees reference, old and new side by side before a new one goes into the game. A figure stays the same character: a new version replaces the old one only when it wins the blind comparison. Ask before changing who or what a figure is. Keep casting movements simple.
- The package Ward_Catacombs_v2, behind the boss, brute, archer and floors, was made by the owner with ChatGPT, confirmed on 2 January 2027. It counts as our own reference art. The references of the runner and the bomber are its `crawler.png` and `bomber.png`.
- Hidden spells have full strength when typed alone, and the version finished with a friend is stronger. A found spell stands in a spell book with empty places for the rest.
- Everybody picks their own upgrade, one new upgrade per element, different fights per run, and elements that open one by one for a new mage: done in REWARDS, parts 1 to 4.
- A level is three or more connected floors with one boss at the end. It is one run of 10 to 15 minutes, and dying means starting again on its first floor. Different fights and rewards come before a town. The second tester can still object to these three lines.
- The mage is for skill: secret spells are strong, and a player is never told about them. The screen names only what you have made. The warrior needs less and hits harder by default. Every press, for developers: [HIDDEN_SPELLS](../HIDDEN_SPELLS.md).
- Red on the floor means one thing: an attack that is about to land.
- Where the signs on the floor (SIGNS, see below) belong in the code, where nothing for them exists yet: a list with a kind and a place per sign in `FloorConfig`, copied into `FloorSettings` like `chest`, and the state of each sign in `FloorRun`, so that it travels to a guest who joins later. Add that state to `BattleChecksum`.
- Builds come regularly and do not wait for final art, mechanics or playtests. Merge one finished task at a time, as soon as its tests pass. What is not finished moves to the next build. Playtest 10 carries both FRIENDS and SPELLS.
- New test versions may be published and posted in Discord without asking each time. Each gets one new post that says which version it replaces. Old posts stay as they are: every edit asks the owner for an approval, and the owner asked on 2 January to stop that. Put several pieces of news in one message.
- Redrawing the warrior, brute, archer and boss is approved, as the same characters. The warrior follows the knight with the lion shield in `Heroes.png`, with a sword. It has the lowest priority of the figures: its design as a character is not finished.
- The first talent of the paladin and of the priest stays a talent. Their bigger steps come from the town, as a specialisation.
- The first level stays short. Winning the first level opens the town, and nobody has to repeat that level every session.
- Won levels and unlocks are saved on every player's own PC, for now, not on a server. The host's state counts in a shared session. An older or shorter save is carried over, never replaced by an empty one. This is the task SAVE, after the plan for the town.
- A place between runs, in the style of Diablo 2 and Hades: both testers agreed on 2 January. Both voted on the kind of place on 2 January: a town and a camp in the forest tie, a hideout inside is an optional room for a certain character, riverboats are out. The abbey with the dungeon must be clearer in the background. Proposed, not decided: a campfire and tents by the abbey that grow into a small town as people move in, with the hideout behind a door later. Nothing is built before both have seen a picture and the cost. "Town" below means that place. It opens when the first level is won, and starts small, with talents, a test room and one new inhabitant. It gets a design and a plan now (HUB). It is built after the new fights and rewards.
- Specialisations come from the town: meet a condition, somebody moves in, do a short task, then swap one slot. The paladin comes first. A talent improves a slot, a specialisation replaces one.
- The four elements open one by one on the first floor, and then stay open.
- The signs on the floor do something when somebody stands in them for about 3 seconds: the Sun heals, the Moon makes the next three spells or hits stronger, the Bell stuns enemies nearby, the Anchor gives a shield for the next hit. Everybody in it gets it, friends make it faster, once per floor, never in red. The owner approved this on 2 January, the second tester can still object. This is SIGNS, after part 4 of REWARDS; the numbers are in the task list.
- The shield of the paladin protects friends but no longer redirects spells. The owner says yes, to try it; the second tester has not answered.
- The new look of the rooms (LOOK), with calmer walls in the background, is approved by the owner and in the combined version.
- Every object in the rooms needs a reason (OBJECTS). The owner approved the plan on 2 January: floor by floor, 1, 2, 3.
- Less delay online (DELAY), high priority. The owner reports a slow online game between two homes far apart (2 January): walking and casting felt about 0.3 seconds late, for everybody. The second tester was the host and the owner the guest. Which playtest it was and how the run ended is not known. On 2 January the owner approved step 1 only: the own hero of a guest walks, dodges and starts a cast at once, and the host still decides the fight. The combining thread measures first and then builds it, planned for playtest 20. Not approved: the computer of a player deciding about hits, and sending only events.
- The second tester proposed objects in the room that you use in a fight (ROOM): weights on chains, explosive barrels, chandeliers, traps, gates, boulders. The main chat finds it fun if it stays small, and too complicated as a whole. One exists already: `HangingWeight`, one on each floor, 400 damage to enemies and 25 to heroes, back after 12 seconds. Only a spell drops it, the main chat found no code that lets the warrior or the computer friends use it, and no text tells players about it. Advice, nothing built, waiting for a yes of the owner or the second tester: first the warrior can drop it and players can see that they can hit it, then one explosive barrel that looks clearly different from the normal ones, then play it. No new button, no spell changes, at most one such object per room, and never in a room with a sign of SIGNS. Not now: gates, boulders, the sword lit at a fire. The second tester likes the combo with a burning chain. Part of it exists: a warrior whose weapon is charged by a fire spell pulls enemies with the chain and leaves fire on the ground. New suggestion, also waiting for a yes: a fire spell on the chain of the hanging weight makes it come down burning and leave fire where it lands, without a change to the spells.
- The rooms should have more depth (DEPTH). The owner said yes on 2 January to a trial with only the boss room, and wants reviewers to measure the depth. The boss room has it since playtest 17: two blind reviewers gave its depth 72 and 70 against 39 and 36 before, with equal readability ([STYLE](../STYLE.md), "Depth and readability"). On 2 January the owner answered that the reviewers and the second tester decide. So the other 19 rooms follow floor by floor, and a floor goes in only if a blind reviewer finds it better and no harder to read. The pale sky stays in the boss room. A boss room floor in perspective was tried and rejected by the second tester: only the floor leaned, the rest did not. The straight floor stays. Floors 1 and 2 are finished and on hold: that answer does not mention their walls, but their pictures were posted together with the leaning floor, so the second tester was asked again. The rest of floor 3 is not started and waits for the same answer. The floor map and the places of all objects are unchanged. After a change in that room, run `tools/rooms/depth/PlaceDepth.cs` again.
- The second tester also agrees with this advice, the owner has not chosen yet: an own team-up spell per pair of classes, a setting in which spells push friends without hurting them, and a serious abbey that is funny through what goes wrong. The game has no name yet.
- Buy nothing. Use what is left of the drawing plan. Online stays on the free service, no new accounts.
- Art from elsewhere needs an open licence, or the line "replace later" in [ART_SOURCES](../ART_SOURCES.md).
- No pull request into `main` until the owner asks.
- Later, chosen: a test room for developers with every spell (the list is `SpellGuide.All`), and a small tutorial. Holy, dark and summoner magic come with specialisations.
- Later, not chosen yet: random rooms, permanent unlocks, tank, archer, more floors.

## Build and test

The owner plays on the same PC. Before you start Unity, a build or a test game, and right before publishing, run `Get-CimInstance Win32_Process -Filter "Name='FourMages.exe'" | Select-Object ProcessId, CommandLine`. A game without any `-fm` option is a person playing: start nothing heavy, close your own windows, do not publish, and never touch that game. An empty line can be a game that is closing; look again after 5 seconds.

Use your own clone for the Unity Editor: two Editors cannot open one folder. The scripts are in `Docs/FourMages/tools`; they arrive with art round 13.

| Step | How | Time |
|---|---|---|
| Open | Unity 6000.7.1f1. Add `com.unity.pipeline` to your clone only, do not commit it | |
| Compile and all tests | `game.sh compile`, then `game.sh test`. All must pass | 2 to 4 minutes with the line below, over 10 without |
| Start the Editor fast | `Unity.exe -batchmode -releaseCodeOptimization -projectPath ... -logFile ...` | |
| Choose class and floor | `game.sh run ChooseClass.cs Cls.W` or `Cls.M`, then `game.sh run OpenDungeon.cs OpenN.Go` | seconds |
| Play all floors, with pictures | `LIMIT=400 game.sh play Floor.AllL`, only the boss: `Floor.BossShots` | about 2 minutes |
| Every new spell, and every landmark room calm and in a fight | `LIMIT=200 game.sh play Floor.Marks` | under 2 minutes |
| Two heroes press the boss into every corner | `game.sh run PressBoss.cs BossWall.Go`. A jump inside the room is fine, a place outside it is not | seconds |
| How strong a party is: 12 whole dungeons for each of four parties, without pictures | `game.sh run PartyRuns.cs Runs.Mixed` answers at once and writes `runs_mixed.txt` beside the clone | 2 to 3 minutes |
| The two parties most people play: one mage or one warrior, 24 dungeons each | `game.sh run PartyRuns.cs Runs.Alone` (`Runs.First` for a mage in the first run ever, `Runs.March`, `Runs.Hunt` and `Runs.Ambush` for one way of fighting in every room), writes `runs_alone.txt` beside the clone. A warrior run that ends as "Exploring" is the test player that stood still, not a lost run | 1.5 minutes |
| 20 fights with both players down | `game.sh run SimulatedFights.cs Sim.Go` | |
| Online, two to four windows | `/mages-online-test`, flags in [ONLINE](../ONLINE.md) | |

Look at the pictures: passed tests do not show a hero behind a wall.

## Public build and release

Only the combining thread does this, since playtest 11. About half an hour, of which two minutes for the build.

1. Merge the exact commit and compile.
2. Link the cloud project in the `ProjectSettings` of your clone. Leave organization and project name empty, they end up in the build. Never commit it.
3. Put the scene `Lobby` first, right before the build: `ConceptProjectSetup` sorts the scenes again after every reload. Build with `Assets/Games/FourMages/BuildProfiles/FourMages-Windows`.
4. Remove the Windows user name from the files, add the licence texts, and pack.
5. Start it: the lobby contacts nobody before a party is made. Play one full run over the real service. Let the previous version try to join: it must be turned away.
6. Publish as a prerelease, download it again and compare the hash.

## Traps

- `ProgressSave` starts a fresh save when the version number differs. The same happens when a class is added, because the lists get longer. Without a carry-over both wipe everybody's levels and talents. Talents are numbered three per class, so a fourth one shifts the numbers and saved talents are read wrongly. Whoever adds a class, a talent or a field first builds the carry-over, with a test that loads today's save text.
- Look at the windows of all players, not only at "out of step 0". In every online version up to playtest 8 the camera of a guest followed the host, and it was in the pictures all along.
- A game window of playtest 10 or older stands still in the lobby while another window is in front. In a test it then looks turned away although it never tried. Bring it to the front, and believe only the message on its screen: "You and the host have different versions of the game."
- Two test games on one PC need different `-fmProfile` values, and two pairs at once also different code files. The host can need more than 11 seconds for its code.
- Runs with `-fmPlay` save no experience.
- A test build from a fresh clone stands still or opens the wrong screen: switch on `Run In Background`, and give the scenes by name with `Lobby` first, because the scene list of the profile was not used from a script. Two online tests at the same time need another `directPort` in `OnlineConfig`.
- A full clone puts the other game into the download: 87 MB instead of 54. Leave its folder out of the clone that builds: `printf '/*\n!/Assets/Games/OrangutanSandbox/\n' | git sparse-checkout set --no-cone --stdin`. Compare the list of files with the pack before it.
- `git checkout -- ProjectSettings` removes the cloud link. The build then works, but cannot go online, without any message.
- Never commit what Unity changes by itself: `Packages`, `ProjectSettings`, `Assets/Shared/ConceptURP.asset`, `Assets/UniversalRenderPipelineGlobalSettings.asset`.
- The Windows build sometimes fails in Netcode's source generator, with "Access denied" or "Could not find a part of the path". Build again; that helped every time. Wait until the Editor has finished compiling first, or the next try fails at once.
- A map can have pockets nobody can leave. `WalkGrid` closes them; still play a whole run.
- Move somebody with `Arena.Push`, never with one large step through `KeepInside`: the closest free place can be on the far side of a wall. That is how the boss got out of its room in playtest 8.
- The boss never passes the openings of Bell court while `shutsDoors` is on, also before the gates shut. With the switch off, players can push and lure him out.
- When several bodies press the boss at once, he can still move up to 3.6 metres in one step, inside his room. It was the same before and may look like a jump. Nobody has looked at it in the game yet.
- The maps still have strips too narrow for a hero. Nobody can be pushed into them now, but they are open.
- A prop you remove from a floor leaves an empty place in the lists of its `RoomView`, and that gives an error every frame. Clear it.
- C# files that arrive while the Editor starts are not compiled. Restart it. Keep it muted, it plays through the speakers.
- With too little free memory the compiler stops without naming an error, and the tests then run the old code. `game.sh compile` says "NOT COMPILED" in that case. Start an Editor only when about 11 GB of commit memory is free; with less, one compile failed on 2 January.
- The chosen class is saved outside the clone, so another Editor on the same PC may change it. Check in the pictures that the right class played.
- In an Editor script, open the scene first. Assets held only by a local variable are unloaded.
- Never change the shared PanelSettings while playing: it is saved.
- A picture with the name of an existing one replaces it silently. A sheet wider than 2048 pixels gets blurred unless its `maxTextureSize` is larger.
- Short effects are over before a picture at triple speed is taken. Play the effect alone.
- To bring a hero to the front, move its SortingGroup, not its parts.
- The scene has two `ParticleStage` objects. Use `BattleEffectsView.particles`.
- Rooms, enemies and heroes all use `Art/LitFigure.shader`, each with its own material and limits (`SpriteLit`, `FigureLit`, `BossLit`, `HeroLit`). A light that seems to do nothing is held back by `_Most` of that material, not by the light. `game.sh compile` does not name shader errors: look for "Shader error" in the log of the Editor.
- The source package of the floors is not in the repository, because the owner has not said that its pictures may be public. A fresh PC cannot rebuild the floors.
