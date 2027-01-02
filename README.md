# Unity concept games

One Unity project for testing game ideas quickly. It opens on a **hub**: a main menu that lists every concept game. Pick one, play it, press Esc to pause or go back to the hub.

| Game | Concept | Status |
|---|---|---|
| [Clean The Flue](Docs/CleanTheFlue/README.md) | Chimney sweep incremental: scrub soot, sell it by the sack, buy better brushes, and find what's stuck in the flue. | Playtest |
| [Clean The Flue: Rooftops](Docs/Rooftops/README.md) | First-person spin-off: walk the terrace roofs, sweep six flues, find lost things, and automate with rotary machines and a soot line of chutes and downpipes down to the merchant's cart. | Prototype |
| [Orangutan Sandbox](Docs/OrangutanSandbox/README.md) | Third-person physics playground: leap from a moving golf cart, swing across the rooftops of a harbour town and drop back in. | Prototype |
| [Four Mages](Docs/FourMages/README.md) | 2D co-op roguelike in pixel art: go down three dungeon floors as a mage or a warrior, finish each other's spells and beat the boss. Alone or online with up to four; the computer plays the empty places. | Prototype |

## How to open it

1. Install **Unity 6.7** (`6000.7.1f1`) with Unity Hub. Newer Unity 6 versions should also work, so let Hub upgrade the project if asked.
2. In Unity Hub, choose **Add > Add project from disk** and pick this folder (the repo root).
3. Open it. On first import, a setup script creates the scenes, adds them to Build Settings with the Hub first, and opens `Assets/Hub/Hub.unity`.
4. Press **Play**.

The **Concept Games** menu in the editor can open the hub or a single game directly, and can rebuild the scenes.

## What every game gets for free

These live in `Assets/Shared` and work in every game:

| System | How to use it |
|---|---|
| Hub main menu | Lists every entry in `ConceptCatalog.Games`, with a pitch, status, description, controls and a Play button. Also has Settings and Quit. |
| Pause menu (Esc) | Resume, Settings, Event log, Restart this game, Back to hub, Quit. |
| Settings | Master, music and sound-effect volume, graphics quality, fullscreen and screen shake, saved between sessions. |
| Event toasts | `ConceptServices.Toasts.Show("text", ToastKind.Good)`. Up to four stack at once, colour-coded with an icon; history appears in the pause menu's event log. |
| Debug panel (F3 or `) | FPS, time scale (x0.25 to x8), the game's own status text, and one button per debug command the game exposes. |

## Adding a new concept

1. Make a folder `Assets/Games/<Name>/Scripts` with an assembly definition that references `ConceptGames.Shared` and `UnityEngine.UI` (copy the Clean The Flue one).
2. Write a root component that implements `IConceptGame` and calls `ConceptRuntime.Register(this)` in `Awake`. That one interface hooks the game into pause, debug and the hub.
3. Add an entry to `ConceptCatalog.Games` in `Assets/Shared/Scripts/ConceptRuntime.cs`, with the scene path and your component's type.
4. Run **Concept Games > Rebuild All Scenes**. The new game appears in the hub. To lay the scene out by hand afterwards, set `SceneIsAuthored = true` in the entry, or the next rebuild wipes your changes. Orangutan Sandbox works this way.

Put each game's runtime-loaded assets under `Assets/Games/<Name>/Resources/<Name>/` so names never clash between games.

## Project layout

```
Assets/
  Hub/                 hub main menu (HubMenu.cs) and Hub.unity
  Shared/              catalog, scene flow, settings, toasts, pause, debug panel, UI kit
    Editor/            first-open setup and the "Concept Games" menu
  Games/
    CleanTheFlue/      Clean The Flue scripts, generated art/audio and scene
    Rooftops/          the first-person spin-off (reuses Clean The Flue's art and audio)
    OrangutanSandbox/  third-person playground, with play mode tests
    FourMages/         2D co-op dungeon with online play and edit mode tests
Art/                   Blender sources and generator scripts
Docs/                  code guidelines, per-game READMEs and design docs
Tools/                 asset generators
```

**Writing code?** Follow the [code guidelines](Docs/CODE_GUIDELINES.md): C# style, Unity rules and the architecture for screens and ECS.

Code is MIT licensed (see [LICENSE](LICENSE)). Each game's README lists its own asset licenses.
