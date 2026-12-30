# Orangutan Sandbox

First playable of the Orangutan Sandbox design document (v0.2): one block of a Pacific Northwest waterfront town, a mischievous orangutan and a golf cart. No way to lose, one optional job.

Open it from the hub, or with **Concept Games > Open Orangutan Sandbox**.

## Controls

| Input | Action |
|---|---|
| WASD, mouse | Move or steer, look |
| Space | The one traversal button: jump, grab, swing to the next hold, climb onto a roof, drop into the cart |
| C or Ctrl | Let go |
| E | Drive or leave the cart, pick up or put down |
| Left mouse | Throw, or use the leaf blower |
| Shift | Handbrake |
| R | Call the cart |
| Esc, F3 | Pause, debug panel |

The hand is chosen automatically, and the free hand keeps carrying.

**Signature stunt:** drive east past the café, press Space beside the awning, swing over the rooftops, then drop from the yellow boat hoist into the cart, which keeps rolling along the loop.

**In this version:** the street, rooftops, boardwalk, hill track and treehouse, reacting townspeople, throwable props, the leaf blower and the Valet Service job.
**Left out, as the document says:** supermarket, skatepark, golf course and outfits.

## How it is built

`SandboxGame` builds everything at run time from the models in `Resources/OrangutanSandbox/Models`. All models, textures and sounds are made by the scripts in `Art/OrangutanSandbox`; nothing is third-party.

Empties in the Blender level become gameplay:

| Name | Meaning |
|---|---|
| `GRAB_<name>` | A hold. Names starting with `cornice` lead up to a roof |
| `LOOP_nnn` | Path the empty cart follows |
| `TRAIL_nnn` | Track to the treehouse (used by the tests) |
| `PROP_<Type>_nnn`, `NPC_<Type>_nnn` | Where props and people start |
| `MARK_<name>` | Start positions, parking spot, treehouse |

Meshes starting with `NC_` have no collision; `COL_` meshes are collision only. Blender X is Unity X, and Blender Y is Unity Z.

### Rebuilding the models

Open `Art/OrangutanSandbox/OrangutanSandbox.blend`, then run in Blender's Python console, with the path to your checkout:

```python
import sys; sys.path.insert(0, r"<repo>\Art\OrangutanSandbox")
import osb_actors, osb_level
osb_actors.build(); osb_level.build()
```

The scripts replace the objects in their collections, so put lasting changes in the scripts. Materials are reused: delete one from the .blend before rebuilding if you changed its colour in `osb_core.py`.

## Tests

**Window > General > Test Runner > PlayMode** has play-throughs of the stunt, the climb, the cart loop, the hill track, the job, props and people, and the hub button. Set the `OSB_SHOTS` environment variable to a folder to save screenshots.
