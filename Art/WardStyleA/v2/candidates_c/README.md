# Version C: one more round on skeleton, runner, bomber and warrior

2 January 2027. **Chosen for the game on 2 January 2027 (all four), to be combined for the next playtest.** Started from version B in `../candidates`. Names, sizes, frame order and pivots are unchanged. Two rounds of drawing, both judged blind by two fresh reviewers each, so no more rounds.

Version C / version B / playtest 13:

| Figure | Round 2, reviewer 1 | Round 2, reviewer 2 | First at playing size | Round 1 |
|---|---|---|---|---|
| Skeleton | 78 / 74 / 70 | 76 / 74 / 67 | playtest 13; C | 72/70/65, 74/69/71 |
| Runner | 73 / 76 / 71 | 80 / 74 / 70 | C; C | 65/73/70, 76/72/69 |
| Bomber | 80 / 74 / 70 | 78 / 73 / 75 | C; C | 78/76/70, 78/74/72 |
| Warrior | 82 / 70 / 74 | 82 / 70 / 75 | C; C | 70/71/77, 77/72/74 |

The reviewers agree on warrior, bomber and skeleton (the skeleton by a few points only). On the runner they disagree enlarged. None reaches 90.

Seen in the running game, next to B and playtest 13, in the same scenes: walking, warning, striking, falling, sword, hammer and chain in four directions, the warrior down. The chain starts at the same place in all three versions. Side by side in `pictures/` (still and moving).

What changed from B:

- Skeleton: the near arm hangs behind the chest, slanted ribs, a shoulder ball, calm teeth, closed ribs from the front.
- Runner: side view drawn by script, so the small traced frames are not needed any more; torn cloak, long near arm, vertebrae on the back.
- Bomber: hands grip the ball, the ball is visible from behind, a chest under the raised ball.
- Warrior: helmet and lion of playtest 13, fuller plume, brighter boots, a lunge with a flying cape.

Still weak:

- Skeleton: stiff from the front, the back of the skull is a bare ball, the heap of ribs at the end of the fall looks like a comb, the blade shows less orange than in playtest 13.
- Runner: the head covers part of the long arm in the side walk, the raised claw at the side is less spread than in B, the purple cloak is close to the colour of the floor (also in B and playtest 13).
- Bomber: loose grey pixels beside the pelvis from behind, the skull narrows at the neck, and after the explosion the ball still lies there whole (as in playtest 13).
- Warrior: the flying cape is stiff like a board, thin legs from the front, the lion on the side shield is a few loose dots, no plume when lying down.

Files: `figures/*.png` have the names of the game. The strips in `figures/warrior` go through `build.py` of the game (`Art/FourMages/warrior/build.py`), which makes `Warrior1-4` and `WarriorGlow`. `warrior/chain.png` is `WarriorChain`, `warrior/chain_hook.png` is `WarriorHook` (only the steel colour changed). `screen/WarriorPortrait1-4.png` are new. `warrior/cut` is unchanged: keep the `WarriorCut` of the game.

Build: `python critters.py <out>`, `python warrior.py <out>`, and `skeleton()` of `models.py` with this folder's `bones.py`. All 139 files were compared with version B: same sizes, hard edges, foot row within one pixel, no warning red.
