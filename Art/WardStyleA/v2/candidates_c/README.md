# Version C: one more round on skeleton, runner, bomber and warrior

2 January 2027. **Not in use and not finished.** Started from version B in `../candidates`. Names, sizes, frame order and pivots are unchanged.

Round 1, blind, two fresh reviewers, version C / B / playtest 13:

| Figure | Reviewer 1 | Reviewer 2 |
|---|---|---|
| Skeleton | 72 / 70 / 65 | 74 / 69 / 71 |
| Bomber | 78 / 76 / 70 | 78 / 74 / 72 |
| Runner | 65 / 73 / 70 | 76 / 72 / 69 |
| Warrior | 70 / 71 / 77 | 77 / 72 / 74 |

The files here are round 2, with these remarks worked in. **Round 2 has not been judged, and nothing was seen moving in the game.**

- Skeleton: the near arm hangs behind the chest, slanted ribs, a shoulder ball, calm teeth, closed ribs from the front.
- Runner: side view drawn by script, so the small traced frames are not needed any more; torn cloak, long near arm, vertebrae on the back.
- Bomber: hands grip the ball, the ball is visible from behind, a chest under the raised ball.
- Warrior: helmet and lion of playtest 13, fuller plume, brighter boots, a lunge with a flying cape.

Still weak: the front views of the skeleton are stiff, the bomber's skull is large, the runner's skull is a cap from behind. The four portraits in `screen` still follow version B.

Build: `python critters.py <out>`, `python warrior.py <out>`, and `skeleton()` of `models.py` with this folder's `bones.py`. All 139 files were compared with version B: same sizes, hard edges, foot row within one pixel, no warning red.
