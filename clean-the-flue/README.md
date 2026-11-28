# Clean The Flue

**A chimney sweep incremental: scrub the soot, sell it by the sack, buy better brushes, and find what's stuck in the flue.**

This is a small playtest prototype made in Unity. It covers one house with one choked chimney, five upgrades, a hidden lost ring, and generated art and audio. The goal is to find out whether the core loop is fun before building more.

![Core loop](Docs/core-loop.png)

## The pitch

The flue at No. 14 Ashby Row is packed solid with soot. The fire smokes back into the parlour, and Grandma swears her ring fell down the chimney in 1871. You start with a hand brush.

The structure is borrowed from *Find The Needle*: one huge pile, one hidden goal, and hand labour that turns into machines. It's applied to a theme where we found no existing incremental game. The full concept is in [Docs/design-write-up.pdf](Docs/design-write-up.pdf).

## How to open it

1. Install **Unity 6** (6000.0 LTS or newer) with Unity Hub. The project was set up for `6000.0.40f1`; any newer Unity 6 version works, so let Hub upgrade it if asked.
2. In Unity Hub, choose **Add > Add project from disk** and pick this folder.
3. Open the project. The first import takes a minute. A setup script then creates `Assets/Scenes/Main.unity`, adds it to Build Settings, and opens it.
4. Press **Play**.

If the scene doesn't open on its own, use the menu **Clean The Flue > Open Main Scene**. Pressing Play in any empty scene also works, because the game builds itself from code.

To share a playable copy without Unity, use **File > Build Profiles** (or **Build Settings**), pick Windows or macOS, and build. Send the playtester the build folder.

## How to play

| Input | Action |
|---|---|
| Hold left mouse on the soot | Scrub it loose |
| Click the sack, or `E` | Sell the soot in your sack |
| `1` to `5`, or click a card | Buy an upgrade |
| Mouse wheel | Zoom |
| `W`/`S`/`A`/`D`, arrow keys, or right-drag | Move the camera |
| `M` | Music on or off |
| `F1` | Help |
| `R` | Restart |
| `F9` | Playtest cheat: +500 coins |

The loop:
1. **Sweep:** scrub cubes of soot until they break and fall to the hearth.
2. **Collect:** the soot fills your sack. A full sack spills anything else you knock loose.
3. **Sell:** click the sack to turn the soot into coins.
4. **Upgrade:** buy a wider brush head, stiffer bristles, a bigger sack, a better soot merchant, or a rotary power brush that sweeps on its own.

Soot gets harder further down and near the walls: loose soot, then soot, caked soot, and tar crust. Tar takes ten times longer than loose soot but is worth four times as much. As the flue clears, the fire burns brighter and the smoke moves from the room to the chimney top.

**Win:** sweep the flue to 95% and find Grandma's ring. The *draught gauge* at the bottom of the screen works like a metal detector: it ticks faster as your brush nears the ring.

## What to tell us after playing

At the end of a run, the game writes a CSV of timestamped events (sales, upgrades, a full sack, the ring found, the win) to `playtest_log.csv` in Unity's persistent data folder. The win screen shows the full path. Please send it along with answers to these questions:

- Did scrubbing feel satisfying in the first 30 seconds? What would make it feel better?
- Was the full sack a fun pressure or just annoying?
- Which upgrade felt best, and which felt pointless?
- Did the draught gauge make finding the ring fun, or was it too easy or too hard?
- Did you want a second, bigger chimney after winning?

## Project layout

```
Assets/
  Resources/Textures   generated textures (brick, roof tiles, soot, sky, UI)
  Resources/Audio      generated sounds (music box waltz, wind, fire, brush, coins)
  Scripts/             all gameplay code (namespace CleanTheFlue)
    GameBootstrap.cs   entry point: builds the scene, wires the loop, win condition
    HouseBuilder.cs    the cutaway house, street and neighbours, built from primitives
    SootColumn.cs      the 11 x 48 x 4 grid of soot cubes, hardness tiers, scrubbing
    BrushController.cs mouse brushing, clicking the sack and ring, draught gauge
    AutoBrush.cs       rotary power brush (automation upgrade)
    Economy.cs         coins, sack and the five upgrades (tune costs here)
    FireplaceFX.cs     fire, smoke, falling soot particles
    GameUI.cs          HUD, shop, title and win screens (uGUI, built in code)
    Editor/ProjectSetup.cs  creates the main scene on first open
Docs/                  design write-up and core loop diagram
Tools/generate_assets.py   regenerates every texture and sound
```

Everything is built in code, so the repo has no prefabs or scenes that can break on merge.

## Tuning

- **Upgrade costs and values:** `Assets/Scripts/Economy.cs`, in the `Upgrades` class.
- **Soot hardness and value per tier:** `TierHp` and `TierValue` in `SootColumn.cs`.
- **Flue size:** `Cols`, `Rows` and `Depth` in `HouseBuilder.cs`. The default is 2,111 cubes.
- **Win threshold and ring reward:** `CleanGoal` in `GameBootstrap.cs`, and `Reward` in `LostRing.cs`.

## Regenerating the art and audio

All textures and sounds are generated procedurally by a script, with no third-party assets. To change them, edit [Tools/generate_assets.py](Tools/generate_assets.py) and run:

```
pip install numpy pillow
python Tools/generate_assets.py
```

## Technical notes

- **Render pipeline:** the Built-in Render Pipeline with the Standard shader. Moving to URP is a later step.
- **Input:** the classic Input Manager. If the project is set to the new Input System only, the setup script switches *Active Input Handling* to *Both* and asks for one editor restart.
- **UI:** uGUI with legacy `Text`.
- **Testing:** the scripts were compile-checked against Unity's reference assemblies, but the first full test run happens when you open the project. If something looks off, check the Console and open an issue.

## Credits and license

Code: MIT, see [LICENSE](LICENSE). Art and audio were generated by `Tools/generate_assets.py` for this project and are released under CC0, so you can use them freely.
