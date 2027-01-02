# Candidates: figures closer to the boss, brute and archer

2 January 2027. **Not judged yet and not in use.** The sheets in `v2/figures`, `v2/warrior`, `v2/screen` and `final` are still the current ones. A candidate replaces a current sheet only after independent reviewers prefer it in a blind comparison and the owner has seen it.

Pictures: [all figures, today and new](pictures/all.png), [three versions of the crack in the boss's bell](pictures/boss_crack.png).

| Figure | What changed |
|---|---|
| Skeleton (walk, swing, fall) | redrawn after `references/Enemies.png`: bone with mauve shadow, bent back, smaller flat-topped skull, curved ribs, knobbed joints; the mark on the back of the skull is gone |
| Runner | same bone colours as the skeleton, worn maroon cloth instead of violet, ribs in the wind-up from the front, pale spine on the back |
| Bomber | same bone colours, faceted iron ball with a warm lower edge, skull lower behind the ball, near arm across the ball |
| Warrior (all actions, four colours, portraits) | every part redrawn after the lion knight of `references/Heroes.png`: darker mauve steel with a warm edge, round helmet with brow and slits, tapering plume, pleated cape, slimmer legs, longer shield with a clearer lion; sword and hammer kept |
| Mages | side walk has a sleeve, a belt and a hem swept back; wands are two pixels thick with a shaded side |
| Boss, `boss_a` | the flame in the bell is a dull ember crack that stays on the metal |
| Boss, `boss_b` | the flame is a dark slit without glow |

Sizes, frame order, pivots and file names are unchanged. `figurecheck.py`, `magecheck.py` and a comparison of every file with the current version: 0 faults. Nothing was tested in Unity or in motion.

## Look at these first when judging

- Warrior: cape and plume are slightly darker than today, so the player colour is a little less loud. The guard pose stands upright; the reference crouches. The cape does not fly.
- Skeleton: from the side the chest is small and busy at playing size. From the front the arms hang stiffly.
- Runner: body and limbs kept their shape, so "short body, thick limbs" still holds.
- Bomber: the skull is still large and the side walk has short legs.
- Mages: only the side walk and the wand changed. The orange mage has no belt.
- Boss: without the flame his front has no bright point that draws the eye.

## Building

`python warrior.py <out>`, `mages.py <out>`, `critters.py <out>` (needs the small traced frames, see `review/models/README.md`), `bosscrack.py <folder with the current boss sheets> <out>`, and `skeleton()` of `models.py` with this folder's `bones.py`. When a candidate is chosen, its script replaces the one in `v2/pipeline` and its sheets go to the current folders.
