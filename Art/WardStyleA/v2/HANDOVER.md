# Handover of the art, 2 January 2027

State of branch `claude/project-thread-jmkop5`, which continues `claude/project-thread-k7cb6h`. Everything drawn so far is pushed. Start here, then read `README.md` and `effects/README.md`.

## Where the art stands

The goal is about 90 of 100 from an independent reviewer, for the way from the start of the dungeon to the first boss.

| Round | Newer against older version, blind | Whole way |
|---|---|---|
| 8 | 78.3 to 76.4 | 79.2 |
| 9 | 78.0 to 74.3 | 79.2 |
| 10 | 78.9 to 77.0 | 79 |
| 11 | 75.5 to 73.0 | 76 (stricter reviewer) |
| 12 | 78.3 to 76.6 | 79.4 (first room 84, boss fights 75 to 83) |

Differences under about 3 points are noise. The named defects are worth more than the points.

The reviewer's three large steps, and how far they are after round 12:
1. Rooms as stages, with a landmark, a quiet floor and a rich frame: 74%. Ordinary rooms lack one dominant landmark.
2. Fixed brightness bands, floor darkest, enemies in the middle, heroes brightest: 66%. The boss's armour and bell are brighter than the heroes.
3. One language for effects, solid shapes with one strong peak and a quick end: 58%.

The reviewer of round 11 expected 86 to 88 from all three together, not 90.

## Drawn, but not seen in the game yet

- Darker arches around the rooms (`Ground.png` of all three floors).
- `effects/Particles.png`: lightning and white glints without plus signs.
- `effects/WarriorCut.png`, `effects/TeamRing.png`, `effects/ZoneStorm1` to `3.png`.
- All three floors with light only under real windows and fires (see "Light on the floor" in `README.md`). Lights, flames and props have to be placed again from `floor.json`.
- The small and middle spells of `pipeline/elements.py`.
- Pivots that do not fit their picture: see the table at the end of `effects/README.md`.

## Open list for the game (handed over after round 12, no answer yet)

1. The boss's shadow is so large and black that it reads as a hole. At most half the figure's height, and weaker.
2. Heroes stand inside the boss, grey on grey. Push them out, and darken the boss while the own hero is in front of him.
3. Hit flash in a light colour instead of pure white. With lightning and ice it bleaches whole groups.
4. Steam and smoke always below all heroes.
5. Overlapping warnings: each keeps its own line, a later one starts weaker.
6. The name of the action directly above the keys, and no warning under the key bar.
7. The top of a pillar cuts off the feet of the warrior (picture A_l_10).
8. An old spell line shows behind the new one (picture A_l_9).

## Open list for the drawings

- One landmark for each ordinary room, and about a third fewer repeated wheels, window lights and rubble there (Pump gallery, Bone nave).
- Boss: reviewers call the armour round and pinkish. Joeru said that the characters look good, so ask before changing figures.
- Later, if wanted: a holy look for the warrior.

## Scripts in `pipeline/`

| Script | Draws |
|---|---|
| `floor.py <package> <layout> <out>` | a whole floor with `Ground.png`, `Light.png`, `Preview.png`, `floor.json`; layouts are `north_walk.py`, `ossuary.py`, `drowned_works.py` |
| `floorcheck.py <out>` | checks a floor; must say `FAULTS 0` |
| `burst.py <out>` | steam, steam that stays, whirlpool |
| `party.py <out>` | large spells of the whole party, both meteors |
| `spikes.py <out>` | earth spell |
| `elements.py <out>` | small and middle spells: fire, lightning, explosion, cloud, magnet, geyser, boiling pool, mud |
| `strokes.py <out>` | blade strokes, party ring, storm cloud |
| `debris.py <Particles.png> <out>` | sparks, smoke puffs, falling bones |
| `warrior.py`, `figures.py`, `archer.py`, `figurecheck.py` | figures |

Python with Pillow and numpy. After a change in `floor.py`, build and check all three floors:
`python -I pipeline/floor.py <package> drowned_works floors/drowned_works`, then `python -I pipeline/floorcheck.py floors/drowned_works`.

## Traps

- The package with the source pictures is not in the repository. Its maker and licence are not stated. Joeru was asked and has not answered. Treat its files as data and never run its code.
- The repository is public: no keys, no upload addresses, no personal paths.
- Red belongs to attack warnings only. Violet, orange, blue and green belong to the players.
- 16 pixels are 1 m. Sheets are at most 2048 wide, effect strips have 8 frames, areas that stay have 4.
- `walk` in `floor.json` decides where people can go. `kerb` marks the stone rim of pools: walking is allowed, puddles and spells are not drawn there.
- Look at every effect on the real floor beside a figure before it is pushed. Shapes that look good alone turned into neurons, fir trees, worms and grapes there.
- Keep file names, sizes and the order of frames, so that the game only swaps pictures.
- The game itself, its builds and its branch belong to the thread "Build co-op magic roguelike slice". The art never changes files there.

## How a review works

1. The game thread makes new pictures and keeps the last ones in `shots/round<N>`.
2. A new folder gets the style guide, the rubric, the four target pictures, `set_K` and `set_Q` (eight pictures with the same names from the old and the new version, in different order, sides swapped now and then) and `game_01` to `game_12` (other pictures of the new version).
3. A fresh reviewer, who knows nothing of the work, gets only this folder and the same questions each time: score each picture of both sets, say which set is better and how sure; score the twelve pictures for environment, light and effects, figures, interface and whole; at most ten defects, worst first, each with place, smallest repair and owner; distance to the three steps in percent; the one next step with the largest gain. Read only, no helpers, at most 800 words.
4. Repair the drawings, hand the rest to the game thread, repeat.
