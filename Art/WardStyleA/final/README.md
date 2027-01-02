# Four mages, Style A

The mage sheets and the skeleton were redrawn on 2 January 2027: see `../v2/review/models/README.md`. The `.aseprite` files, the scores and the rebuild commands below belong to the older drawings.

Per mage 12 strips of 64 x 64 cells, untrimmed: `idle` 4 frames at 140 ms, `walk` 6 at 90 ms, `cast` 60, 80 and 120 ms, each for S, E, N, W. Foot anchor (32, 56) from the top left, which is Unity pivot (0.5, 0.125). Point filter, no mipmaps, no compression.

The `.aseprite` files hold the same frames with separate layers (boots, robe, arms, wand, hat, cleanup), tags and frame times.

Independent scores, last full round: violet 86, blue 85, green 87, orange 85 of 100, no blockers. The round before gave 87, 89, 89, 87. After the last round one defect was fixed in orange (the curl of the hat closed in some frames); that fix was checked by program and by eye, not scored again.

Not tested yet: inside Unity, at game speed with the real camera.

Rebuild: `cd pipeline`, then `python build.py <violet|blue|green|orange> <out folder>` (needs Pillow).

# Enemies and rooms, Style A

`enemies/` and `rooms/` replace the game's pictures one to one: same names, sizes, rows and pivots. `rooms/FLAMES.md` lists where the painted flames are.
Round 8. Blind scores: boss hall 87, courtyard 86, chapel 86, boss 86, skeleton 85, runner 85, bomber 84, graveyard 84, brute 83, archer 82; loose things 86 (not blind). Table in `work/set_r08/REVIEW.md`.
Round 3 was played in the real game: 61 tests pass, 214 frames per second on average with 109 enemies.
Rebuild: `pipeline/skeleton.py`, `crowd.py`, `falls.py`, `brute.py`, `boss.py`, the four room scripts, then `touchup.py` and `props.py`; check with `setcheck.py`.
