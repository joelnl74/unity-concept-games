# Four mages, Style A

Per mage 12 strips of 64 x 64 cells, untrimmed: `idle` 4 frames at 140 ms, `walk` 6 at 90 ms, `cast` 60, 80 and 120 ms, each for S, E, N, W. Foot anchor (32, 56) from the top left, which is Unity pivot (0.5, 0.125). Point filter, no mipmaps, no compression.

The `.aseprite` files hold the same frames with separate layers (boots, robe, arms, wand, hat, cleanup), tags and frame times.

Independent scores, last full round: violet 86, blue 85, green 87, orange 85 of 100, no blockers. The round before gave 87, 89, 89, 87. After the last round one defect was fixed in orange (the curl of the hat closed in some frames); that fix was checked by program and by eye, not scored again.

Not tested yet: inside Unity, at game speed with the real camera.

Rebuild: `cd pipeline`, then `python build.py <violet|blue|green|orange> <out folder>` (needs Pillow).
