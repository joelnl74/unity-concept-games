# Candidates: figures closer to the boss, brute and archer

2 January 2027. **Not in use.** The sheets in `v2/figures`, `v2/warrior`, `v2/screen` and `final` are still the current ones. A candidate replaces a current sheet only after independent reviewers prefer it in a blind comparison and the owner has seen it.

Pictures: [all figures, current and final set](pictures/final.png), [three versions of the crack in the boss's bell](pictures/boss_crack.png).

## Blind results so far

Two fresh reviewers per round, sides swapped. Points are candidate / the version it was compared with. Reviewers differ by up to 11 points on the same figure here, so small differences mean little.

| Figure | Round 1, against the current version | Round 2 | Base of the final set |
|---|---|---|---|
| Warrior | 80 / 70, 76 / 74 | 78 / 77, 71 / 82, against round 1 | round 1 |
| Skeleton | 71 / 66, 75 / 71 | 79 / 73, 72 / 78, against round 1 | round 2 with the lower head of round 1 |
| Runner | 65 / 72, 69 / 71 | 74 / 78, 73 / 70, against the current version | current version |
| Bomber | 66 / 79, 72 / 77 | 78 / 79, 80 / 73, against the current version | round 2 |
| Mages | about 72 to 74 / 77 to 81 | 76 to 77 / 79 to 85, against the current version | current version |

**The files in this folder are the final set of round 3. This set has no scores yet.**

| Figure | What the final set is |
|---|---|
| Warrior | round 1 (dark mauve steel, every part redrawn after the lion knight), with two clear visor slits from the side, one upright mark on the shield's edge, fold lines in the side cape and a lion with a free margin |
| Skeleton | round 2 (calm ribs, pelvis, dark gap between arm and chest, jaw), head sunk between the shoulders, flat mouth instead of a notched one |
| Runner | current version, with ribs in the front wind-up, a broken-up spine in the middle of the back, and a raised arm from the shoulder with a smaller hand |
| Bomber | round 2 (fingers round the ball, longer legs), with sloping shoulders and a short neck, a chest under the raised ball, and cooler shadow on the skull |
| Mages | current version; the black hook in the side walk is now the dark robe colour, and the wand has one tan pixel more at the hand. At most 15 pixels differ in a side walk frame, at most 3 in any other |
| Boss, `boss_a` and `boss_b` | a dull ember crack, or a dark slit without glow |

Sizes, frame order, pivots and file names are unchanged. `figurecheck.py`, `magecheck.py` and a comparison of every file with the current version: 0 faults. Nothing was tested in Unity or in motion.

## Still weak

- Warrior: from the side, boots and the back of the helmet are dark and can sink into a dark floor. The guard stands upright, the cape does not fly, and the plume is smooth.
- Skeleton: the near arm covers part of the ribs in the side walk; from behind the skull is a plain round shape.
- Runner: short body and thick limbs are unchanged.
- Bomber: the skull is still large.
- Mages: the side walk has no separate hanging sleeve as in the reference.

## Building

`python warrior.py <out>`, `mages.py <out>`, `critters.py <out>` (needs the small traced frames, see `review/models/README.md`), `bosscrack.py <folder with the current boss sheets> <out>`, and `skeleton()` of `models.py` with this folder's `bones.py`. When a candidate is chosen, its script replaces the one in `v2/pipeline` and its sheets go to the current folders.
