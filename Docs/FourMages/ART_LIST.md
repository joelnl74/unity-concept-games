# Pictures the game uses, for redrawing enemies and rooms

All files are in `Assets/Games/FourMages/Art`. 16 pixels = 1 metre, point filter, no compression, no mipmaps, nothing is scaled in the game. The screen shows 640 x 360 pixels (40 x 22.5 m), on a Steam Deck 640 x 400.

A new picture with the **same name, cell size and order** drops straight in. Another cell size is possible for a figure: note the cell size and the pixel of the foot.

## Enemies

Rows: down, left, right, up. Columns: step, standing, other step, then the attack. So three pictures of walking, played as 1 2 3 2. Foot at the bottom middle of the cell, 1.3 pixels above the edge. Draw the soft shadow nowhere: the game adds it. `...Fall` is one row of five, six for the boss: falls apart, once.

| File | Cell | Columns | Attack column | Walk pictures a second | Foot in `...Fall`, from below |
|---|---|---|---|---|---|
| `Skeleton` | 24 x 32 | 4 | replaced by `SkeletonSwing` | 8 | |
| `SkeletonSwing` | 40 x 36 | 4 | weapon up, then three pictures of the hit | | |
| `Runner` | 24 x 32 | 4 | weapon up | 13 | |
| `Brute` | 40 x 48 | 4 | arms up | 5 | |
| `Archer` | 32 x 32 | 4 | bow drawn | 7 | |
| `Bomber` | 32 x 32 | 4 | fuse burning, bomb held out | 12 | |
| `Boss` | 80 x 80 | 6 | ball up, ball down, calling skeletons | 4 | |
| `SkeletonFall`, `RunnerFall`, `ArcherFall`, `BomberFall` | 24 x 32 | 5 | | 0.6 s in all | 7 px |
| `BruteFall` | 40 x 48 | 5 | | 0.6 s in all | 7 px |
| `BossFall` | 96 x 80 | 6 | | 0.6 s in all | 7 px |
| `Dummy` | 32 x 32 | 1 | | | 1.3 px |

Also `FlyingArrow` 16 x 5 (points right), `BoneDrop` 16 x 21 (falls from above).

Up to 110 enemies at once, so mid-tone, little detail, clear outline. Kinds must differ in outline, not only in colour. No red: red is only a warning on the floor.

## Rooms

One picture per room with floor, walls and everything beyond them, in one piece. The middle of the picture is the middle of the floor. Places below are metres from there, right and up.

| File | Pixels | Floor, metres | Gates where skeletons come in | Doors to the next room | Things on the floor (place, radius) |
|---|---|---|---|---|---|
| `Courtyard` | 1216 x 832 | 48 x 28 | (-24, 0) (24, 0) (0, 14) | the same west and east gate | none; four torches on the wall at y 15.1, x -21 -7 7 21, beside the painted candles |
| `Graveyard` | 960 x 704 | 36 x 24 | (-18, 0) (18, 0) | (0, 12) | `Gravestone1` (-10, 5) (6, -5); `Gravestone2` (-5, -4) (10, 4) (-12, -6), radius 1.1; `Angel` (0, 4.5), 1.3 |
| `Chapel` | 896 x 736 | 32 x 26 | (-16, 0) (16, 0) | (0, 13) | `Pillar1` at x -8, 0, 8 and y 4.5, -4.5, radius 1 |
| `BossHall` | 928 x 704 | 34 x 24 | (-17, 0) (17, 0) | none | `Pillar1` at x -10, 10 and y 6, -6, radius 1.1; the boss starts at (0, 3) on a seal in the floor |

Floors, gates and things must stay at these places: the rules of the fight use them. The floor is the quietest and darkest part, brightness 30 to 45 of 255 in the drawing. The light in the game brings it to about 55.

| Loose thing | Pixels | Foot, from below |
|---|---|---|
| `Gravestone1`, `Gravestone2` | 44 x 52, 44 x 66 | 13, 12 |
| `Pillar1` | 44 x 72 (not higher, mages disappear behind it) | 12 |
| `Angel` | 64 x 100 | 15 |
| `DoorClosed`, `DoorOpen` | 80 x 80 | bottom edge |
| `SignGraveyard`, `SignChapel`, `SignBoss` | 32 x 32 | middle |
| `Torch` | 4 pictures of 32 x 32 in a row | middle |

Light cones, torch glow, fog, dust and shadows are separate layers in the game: do not draw them on the floor.

`Art/FourMages/rooms/layout` has one mask per room at full size: grey the floor, blue the gates for skeletons, orange the door to the next room, green the things on the floor. The side gates of the courtyard are also its two doors. `Art/FourMages/rooms/*.py` draws the current rooms.
