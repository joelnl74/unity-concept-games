# Depth for a room

Draws the Bell court with the depth of the concept picture, and a sample of water with depth. Only this one room has it; the other rooms follow floor by floor. How it is judged: [STYLE](../../../STYLE.md), "Depth and readability".

| File | Does |
|---|---|
| `stone.py` | Building blocks: palette, coursed stone, pointed arches with thickness, blocks with a lit top and a dark front, ivy |
| `far.py` | The sky and the far broken abbeys |
| `persp.py` | The floor that lies down: rows of tiles get lower towards the back, long joints come together, the circle is an oval. `persp.py persp.png .28`, then `court.py persp.png` |
| `court.py` | The ground picture with holes where the sky shows, the low walls and piers in front, the bells |
| `things.py` | The tomb with a visible side, the thrown shadows |
| `install.py` | Copies the pictures into the project, with `places.txt` and `shadows.txt` |
| `PlaceDepth.cs` | Puts all of it into `NorthWalk.unity`. Run it again after a change, also by another thread: it replaces only its own work |
| `DepthLook.cs` | The pictures for the reviewers: `Court` (3 quiet, 4 in a full boss fight), `Rooms` (the six other rooms), `Water`. `Speed` measures how long a picture of the full fight takes |
| `water.py` | The water sample. A picture only, nothing in the game uses it |
| `board.py` | The boards that lay the concept picture, old and new side by side |

Work in a folder `work` beside a clone called `depth`, with Python, Pillow, NumPy and SciPy. Put in it the scripts, `void.png` (where the dark layer outside the rooms was), `ground_before.png` (`Ground.png` of this floor at commit c98db3d8) and the two concept pictures brought down to 640x360 as `Bell_Tower_med.png` and `Flooded_Crypt_med.png`. At that size they fit the pixels of the game, so the bells are cut from them. Then: `far.py`, `things.py`, `persp.py persp.png .28`, `court.py persp.png`, `install.py`, and `game.sh run rooms/depth/PlaceDepth.cs PlaceDepth.Go`.

Rules that the blind rounds taught:

- The low wall in front begins where the floor ends, and is drawn under figures and red edges. A wall drawn over them hid feet and edges, and cost up to 8 points of readability.
- Something that burns does not turn faint: its fire would float. Other things in the court go to 62%, not 40%: fainter looks like a fault.
- The distance stays darker than the figures and lighter than the stone around it.
- The floor map does not change, so a room with depth plays exactly as before.
