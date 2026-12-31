# Orangutan Sandbox: playtest with five new players

Tests the five success signals from section 9 of the design document. One player at a time, about 35 minutes each.

**Spoiler:** the game's card in the hub explains the signature stunt (`Assets/Shared/Scripts/ConceptRuntime.cs`, around line 78), which spoils signal 1. Until that text is removed, do not let players see the hub.

**Who:** five people who have never seen or heard about this game. All can play with mouse and WASD; three play action games often, two now and then.

## Before each player

1. Open the town, press F3 and click **Playtest log on / off** until the message says **ON**. The choice is remembered, and the message returns each time the town loads.
2. Press Esc and choose **Restart this game**, for a fresh town and a new log file.
3. Hand over the controls table from the [README](README.md), without the text below it.

Logs are in `%USERPROFILE%\AppData\LocalLow\DefaultCompany\unity-concept-games\Orangutan Sandbox playtest logs`. They stay on this computer and hold no personal data; add a player number to the file name, not a name. Switch the log off after the last player.

## During the session (20 minutes at most)

- **Say:** "You are an orangutan in a small town. Do whatever you like and think aloud. I am testing the game, not you, and it logs what happens. Stop whenever you have had enough."
- **Do not say:** stunt, roof, swing, "try the cart" or "try that again". Do not react to what they do. If they ask, say "What would you try?" Help only when a bug has them stuck.
- **Watch, and note the time:** Is the leap towards the awning on purpose or an accident? What do they do right after a failure? What do they make up for themselves after the job? What do they try to grab or use that does not work? When do they get bored?

## Questions afterwards

1. What was the best thing you did, and how did you find out it was possible?
2. Was there something you wanted to do again, or gave up on? Why?
3. What would you do with ten more minutes?

## Pass marks

These are proposals, not known industry values. Agree on them before the first player. Each log ends with the numbers per signal.

| Signal | A player passes with | Goal |
|---|---|---|
| 1. Attempts the stunt without being told how | An attempt that reached at least one hold, on purpose according to your notes | 3 of 5 |
| 2. Repeats it voluntarily | At least 2 retries within 60 s | 3 of 5 |
| 3. Free roam without an objective | At least 5 minutes after the valet job, less than a quarter of it standing still | 4 of 5 |
| 4. Grab points in more than one way | At least 10 different holds, reached from at least 3 of: ground, cart, air, another hold | 4 of 5 |
| 5. Picks up props and experiments | At least 3 kinds of prop and 3 throws, or a prop or the leaf blower used while hanging or driving | 4 of 5 |

- If the job was never finished, judge signal 3 from your notes.
- The game shows its keys at the start and beside props, and "Cause chaos downtown" after the job. "Unprompted" here means that no person gave them the idea.
- Five players show what goes wrong, not percentages. If a signal misses by one player, test more people before changing the design.

## The picture behind the first screen

The town behind the two orangutans is a picture, so the first screen opens at once and never starts the town. After the town has changed, take it anew with **Concept Games > Orangutan Playtest > Take The Picture Behind The First Screen**. The sea, the boats and the jetty in front of it are real; outfits and what the orangutans do are set on **Orangutan Left** and **Orangutan Right** in the scene.

## Settings of the Windows build

Set in `BuildProfiles/Orangutan-Windows`, which has player settings of its own. Measured 2026-12-31 on an RTX 5080 and an i9-14900K.

- **Company and product name** stay `DefaultCompany` and `Orangutan`. Windows keeps settings and progress under them, so new names need code that moves the old ones first. Do that before a public release, not between two playtests.
- **Icon:** `UI/GameIcon.png`, a portrait taken in the game.
- **Mono or IL2CPP:** the frame time is the same. IL2CPP starts in 2.1 s instead of 2.5 to 3.4, loads the town in 0.5 s instead of 1.0 to 1.2 and needs about 80 MB less memory; it is 340 MB instead of 303 and builds in 8 minutes instead of 4. Mono for quick playtests, IL2CPP for a release, after a two-player test with it.
- **Window:** starts at 1280 x 800 so that two players fit on one screen. Fullscreen at the size of the display suits a release better. Run In Background has to stay on, or the other player loses the connection.
- **Size:** 112 MB are meshes, 75 of them `Level.fbx`. 9.5 MB are pictures of Clean The Flue, because everything in a `Resources` folder is built into every game; moving them out of it, or this game into a project of its own, saves that.
- **Not needed in the game:** the packages Recorder and MCP for Unity (Editor only), and the modules Tetgen, Sprite Mask, Smart Strings and Localization Runtime. They cost little; remove them in the Package Manager when nobody uses them. The always-included shaders are for the other games here; all shaders together are 2.9 MB.
- **Splash screen:** Unity's own. It can be switched off in the profile.
