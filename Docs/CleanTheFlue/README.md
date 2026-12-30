# Clean The Flue

**A chimney sweep incremental: scrub the soot, sell it by the sack, buy better brushes, and find what's stuck in the flue.**

This is a small playtest prototype made in Unity. It covers one house with one choked chimney, five upgrades, a hidden lost ring, and generated art and audio. The goal is to find out whether the core loop is fun before building more.

![Core loop](core-loop.png)

## The pitch

The flue at No. 14 Ashby Row is packed solid with soot. The fire smokes back into the parlour, and Grandma swears her ring fell down the chimney in 1871. You start with a hand brush.

The structure is borrowed from *Find The Needle*: one huge pile, one hidden goal, and hand labour that turns into machines. It's applied to a theme where we found no existing incremental game. The full concept is in [design-write-up.pdf](design-write-up.pdf).

## How to open it

Clean The Flue is one of the games in this repo's Unity project. Open the project (see the [main README](../../README.md)), press Play on the Hub scene and choose **Clean The Flue**. To skip the hub, use **Concept Games > Open Clean The Flue** in the editor.

## How to play

| Input | Action |
|---|---|
| Hold left mouse on the soot | Scrub it loose |
| Click the sack, or `E` | Sell the soot in your sack |
| `1` to `5`, or click a card | Buy an upgrade |
| `Tab` | Talent tree |
| Mouse wheel | Zoom |
| `W`/`S`/`A`/`D`, arrow keys, or right-drag | Move the camera |
| `M` | Music on or off |
| `F1` | Help |
| `Esc` | Pause: settings, event log, restart, back to hub |
| `F3` | Debug panel: coins, fill sack, max upgrades, reveal ring, clean %, time scale |

With a controller: left stick aims the brush, `RT` or `A` scrubs and clicks, `X` sells, `Y` opens the talents, `LB`/`RB` zoom, the right stick moves the camera, `Menu` pauses, `View` shows the help. In menus `A` confirms and `B` goes back.

The loop:
1. **Sweep:** scrub cubes of soot until they break and fall to the hearth.
2. **Collect:** the soot fills your sack. A full sack spills anything else you knock loose.
3. **Sell:** click the sack to turn the soot into coins.
4. **Upgrade:** buy a wider brush head, stiffer bristles, a bigger sack, a better soot merchant, or a rotary power brush that sweeps on its own. The talent tree (`Tab`) groups them into Brushwork, Business and Machinery. Some levels need levels in another branch first: the rotary brush, for example, needs stiffer bristles and a soot merchant.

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
Assets/Games/CleanTheFlue/
  Resources/CleanTheFlue/Textures   generated textures (brick, roof tiles, soot, sky)
  Resources/CleanTheFlue/Audio      generated sounds (music box waltz, wind, fire, brush, coins)
  Scripts/                          all gameplay code (namespace CleanTheFlue)
    GameBootstrap.cs   entry point: builds the scene, wires the loop, debug commands, win condition
    HouseBuilder.cs    the cutaway house, street and neighbours, built from primitives
    SootColumn.cs      the 11 x 48 x 4 grid of soot cubes, hardness tiers, scrubbing
    BrushController.cs mouse brushing, clicking the sack and ring, draught gauge
    AutoBrush.cs       rotary power brush (automation upgrade)
    Economy.cs         coins, sack, the five upgrades and their talent-tree gates (tune here)
    TalentScreen.cs    the full-screen talent tree
    FireplaceFX.cs     fire, smoke, falling soot particles
    GameUI.cs          HUD, side shop, intro and win screens
```

## Tuning

- **Upgrade costs, values and talent gates:** `Economy.cs`, in the `Upgrades` class.
- **Soot hardness and value per tier:** `TierHp` and `TierValue` in `SootColumn.cs`.
- **Flue size:** `Cols`, `Rows` and `Depth` in `HouseBuilder.cs`. The default is 2,111 cubes.
- **Win threshold and ring reward:** `CleanGoal` in `GameBootstrap.cs`, and `Reward` in `LostRing.cs`.

## Regenerating the art and audio

All textures and sounds are generated procedurally by a script, with no third-party assets. To change them, edit [Tools/generate_clean_the_flue_assets.py](../../Tools/generate_clean_the_flue_assets.py) and run:

```
pip install numpy pillow
python Tools/generate_clean_the_flue_assets.py
```

## Technical notes

- **Render pipeline:** the Built-in Render Pipeline with the Standard shader. Moving to URP is a later step.
- **Input:** the Input System. Keys and controller buttons are in `Input/FlueActions.inputactions`, speeds in `Input/FlueInputConfig.asset`.
- **UI:** UI Toolkit. Layout and look are in `UI/` (UXML and USS), the shared look in `Assets/Shared/UI/Concept.uss`.
- **Testing:** the scripts were compile-checked against Unity's reference assemblies, but the first full test run happens when you open the project. If something looks off, check the Console and open an issue.

## Credits and license

Code: MIT, see [LICENSE](../../LICENSE). Art and audio were generated by `Tools/generate_clean_the_flue_assets.py` for this project and are released under CC0, so you can use them freely.
