# Depth for a room

Draws the Bell court with the depth of the concept picture, and a sample of water with depth. Floors 1 and 2 get blocks, arches, second storeys and thrown shadows from one script, `level.py`. The other rooms of floor 3 follow. How it is judged: [STYLE](../../../STYLE.md), "Depth and readability".

| File | Does |
|---|---|
| `stone.py` | Building blocks: palette, coursed stone, pointed arches with thickness, blocks with a lit top and a dark front, ivy |
| `far.py` | The sky and the far broken abbeys |
| `court.py` | The ground picture with holes where the sky shows, the low walls and piers in front, the bells |
| `things.py` | The tomb with a visible side, the thrown shadows |
| `install.py` | Copies the pictures into the project, with `places.txt` and `shadows.txt` |
| `PlaceDepth.cs` | Puts all of it into `NorthWalk.unity`. Run it again after a change, also by another thread: it replaces only its own work |
| `DepthLook.cs` | The pictures for the reviewers: `Court` (3 quiet, 4 in a full boss fight), `Rooms` (the six other rooms), `Water`, `FirstFloor` and `SecondFloor` (every room, and three full fights). `Speed` measures how long a picture of the full fight takes |
| `level.py` | A whole floor at once, from its painted picture and its walk map: walls of blocks with a lit top and a dark front, arches under the edges, a second storey, shadows of walls and objects, deeper pools. `floor1.json` and `floor2.json` say where |
| `floor_map.py` | The walk map and the list of objects that `level.py` needs |
| `water.py` | The water sample. A picture only, nothing in the game uses it |
| `board.py` | The boards that lay the concept picture, old and new side by side |

Work in a folder `work` beside a clone called `depth`, with Python, Pillow, NumPy and SciPy. Put in it the scripts, `void.png` (where the dark layer outside the rooms was), `ground_before.png` (`Ground.png` of this floor at commit c98db3d8) and the two concept pictures brought down to 640x360 as `Bell_Tower_med.png` and `Flooded_Crypt_med.png`. At that size they fit the pixels of the game, so the bells are cut from them. Then: `far.py`, `things.py`, `court.py`, `install.py`, and `game.sh run rooms/depth/PlaceDepth.cs PlaceDepth.Go`.

For floor 1 or 2, work in a folder beside the clone with `level.py`, `stone.py`, `floorN.json`, `ground_before.png` (`Ground.png` of that floor at commit 36ccb634) and `tree.txt` (what `../objects/scene.py` prints). Then: `floor_map.py ../depth NorthWalk NorthWalk .` (floor 2: `Ossuary Ossuary`) and `level.py ground_before.png walk.png Ground.png floor1.json`. Only `Ground.png` changes, not the scene. The shadows of the objects are painted into it, so run both again when an object moves.

Rules that the blind rounds taught:

- The low wall in front begins where the floor ends, and is drawn under figures and red edges. A wall drawn over them hid feet and edges, and cost up to 8 points of readability.
- Something that burns does not turn faint: its fire would float. Other things in the court go to 62%, not 40%: fainter looks like a fault.
- The distance stays darker than the figures and lighter than the stone around it.
- An arch below a floor is whole, has a sill and is dark purple, never black: a cut or black one looks like a hole or a way out.
- A row of wall stones has no gaps and reaches the next wall. A flat stone between raised ones looks like a missing one.
- A side wall stops above the front of a back wall, or it covers the torch holders and the flames float.
- A fire takes away the shadow beside it.
- The floor map does not change, so a room with depth plays exactly as before.
