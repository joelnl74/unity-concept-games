# Candidates: figures closer to the boss, brute and archer

2 January 2027. **Not in use.** The sheets in `v2/figures`, `v2/warrior`, `v2/screen` and `final` are still the current ones. A candidate replaces a current sheet only after independent reviewers prefer it in a blind comparison and the owner has seen it.

Picture: [three versions of the crack in the boss's bell](pictures/boss_crack.png).

## First candidate, judged blind by two reviewers

| Figure | New / current, reviewer 1 | New / current, reviewer 2 | Preferred |
|---|---|---|---|
| Skeleton | 71 / 66 | 75 / 71 | new, twice |
| Warrior | 80 / 70 | 76 / 74 | new, twice |
| Runner | 65 / 72 | 69 / 71 | current, twice |
| Bomber | 66 / 79 | 72 / 77 | current, twice |
| Mages | about 72 to 74 / 77 to 81 | the same | current, twice |

So round 2 builds on the first candidate for skeleton and warrior, and on the current version for runner, bomber and mages. **The files in this folder are round 2. They have no scores yet.**

| Figure | What changed in round 2 |
|---|---|
| Skeleton, against the first candidate | front and back: three calm rib rows, pelvis, neck and a dark gap between arm and chest; side: lower skull with a jaw, ribs as three bars, legs apart in the passing frame, rear arm stretched back in the lunge |
| Warrior, against the first candidate | side: warm light edge on helmet and boots, far leg lighter, visor with one slit, cape in folds with cloth across the shoulder, one upright mark on the shield's edge; plume with feather breaks; lion with a free margin; player colour almost as bright as in the current version |
| Runner, against the current version | ribs in the front wind-up, pale upper edge on the cloth, raised hand with a full arm from the shoulder, spine in the middle of the back |
| Bomber, against the current version | neck and shoulders from the front, fingers round the ball from the side, longer legs in the side walk, cleaner bands on the ball |
| Mages, against the current version | side walk: no black hook, belt with buckle across the robe; side cast: robe with long folds; wand two pixels thick at the hand and one at the tip |
| Boss, `boss_a` and `boss_b` | unchanged: a dull ember crack, or a dark slit without glow |

Sizes, frame order, pivots and file names are unchanged. `figurecheck.py`, `magecheck.py` and a comparison of every file with the current version: 0 faults. Nothing was tested in Unity or in motion.

Pictures of round 2: [all figures, current and new](pictures/all.png), [skeleton and warrior, first candidate and round 2](pictures/round2_first_candidate.png).

## Still weak

- Mages: in the side walk the sleeve is only a light shape above the belt, not a hanging sleeve with an opening as in the reference. The orange mage has a darker sash instead of a brown belt.
- Skeleton: the near arm covers part of the ribs in the side walk; from behind the skull is a plain round shape.
- Warrior: the guard stands upright and the cape does not fly; the shield's edge shows a bar, not a lion.
- Runner: short body and thick limbs are unchanged. The spine is very regular.
- Bomber: the skull is still large, and from the front the arms cover the sides of the ball.

## Building

`python warrior.py <out>`, `mages.py <out>`, `critters.py <out>` (needs the small traced frames, see `review/models/README.md`), `bosscrack.py <folder with the current boss sheets> <out>`, and `skeleton()` of `models.py` with this folder's `bones.py`. When a candidate is chosen, its script replaces the one in `v2/pipeline` and its sheets go to the current folders.
