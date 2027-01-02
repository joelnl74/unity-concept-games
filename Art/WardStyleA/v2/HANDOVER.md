# Handover of the art, 2 January 2027

State of branch `claude/project-thread-jmkop5`, which continues `claude/project-thread-k7cb6h`. Everything drawn so far is pushed. Start here, then read `README.md` and `effects/README.md`.

## Where the art stands

The goal is 90 of 100 or higher from independent reviewers, measured against our own reference art in `Art/WardStyleA/references`, for the way from the start of the dungeon to the first boss. This was passed on from Discord on 2 January 2027 and counts from the next round on. The starting numbers are under "Against the reference art" below. All numbers in this table answer the older question, how good the picture is. The two scales must not be compared.

| Round | Newer against older version, blind | Whole way |
|---|---|---|
| 8 | 78.3 to 76.4 | 79.2 |
| 9 | 78.0 to 74.3 | 79.2 |
| 10 | 78.9 to 77.0 | 79 |
| 11 | 75.5 to 73.0 | 76 (stricter reviewer) |
| 12 | 78.3 to 76.6 | 79.4 (first room 84, boss fights 75 to 83) |
| 13b (playtest 9) | **77.8 to 72.0**, newer one better in 8 of 8 | 77 (light and effects 75, rooms 82) |

Differences under about 3 points are noise. The named defects are worth more than the points.

In round 13b every patch of light that made no sense was in the older version. The reviewer's list for the next version:

| No. | What | Who |
|---|---|---|
| 1 | Enemies sink into the floor (corridor: skeletons 15, floor 20 of 255). Fixed bands: floor 20 to 30, enemies 60 to 90 everywhere, heroes above that | game |
| 2 | Spells pile up on the hero. A new reaction quickly fades older ground effects to about 30 % | game |
| 3 | The key bar has no backing, braziers and skeletons show between the keys | game |
| 4 | The name of a reaction covers the fight above the key bar. Move it under the top edge | game |
| 5 | The party panel hides part of the fight at the left edge. Fade it while something important is behind it | game |
| 6 | The boss swings between burnt out and dull. Limit the light on him in both directions | game |
| 7 | Small rooms at the lower edge: almost half the picture is empty darkness. Keep the camera inside the floor | game |
| 8 | Floor pictures (sun, book, bell, anchor) too bright | drawing, done after the review |
| 9 | Storm cloud looks like violet cloth | drawing, done after the review |
| 10 | Light from the stairs fell straight while all other light slants | drawing, done after the review |

### Against the reference art, starting numbers (playtest 9)

Two fresh reviewers, sides swapped for one, 19 fixed pictures, 2 January 2027. Neither was told which set is the reference. They agree within 4 points on every part and name nearly the same differences, in another order.

| Part | First | Second | Mean | Largest difference | Second largest |
|---|---|---|---|---|---|
| Heroes | 76 | 76 | **76** (mages about 82, knight about 61) | Knight: round helmet, tiny legs, small cross shield; the reference has a slit visor, visible legs, a large lion shield (drawing) | Mages: narrower body and sleeves, thinner outline (drawing), which sinks into the dark floor (game) |
| Enemies | 62 | 65 | **63.5** | Brute: horned helmet, loose round plates, hardly a cape; the reference has a closed helmet, broad shoulders, a large torn cape (drawing) | Archer: round hood, skull face, short tunic; the reference has a pointed hood, black face with eyes, long cloak (drawing) |
| Boss | 70 | 66 | **68** | Armour: round shiny balls; the reference has angular matte plates with thin warm edges (drawing, the light makes it stronger) | Weapon: short grey chain from the hand; the reference has a bronze chain from the top of the bell to a bronze ball (drawing) |
| Spells | 61 | 57 | **59** | Steam and storm cloud: soft and see-through; the reference has solid curls in clear tones (drawing) | Magma and lightning: round patch, short zigzags; the reference has one branching crack with rocks, branching bolts with a glow on the floor (drawing) |
| Rooms and light | 67 | 66 | **66.5** | Floor far too dark, see below (game) | No shining reflections on small wet tiles, flat window shapes on large tiles instead (drawing and game) |

Single pictures lie between 56 (steam) and 72 (first room).

**The change with the largest gain, named by both:** more base light. Measured: the open floor of the reference is 57 to 64 of 255, in the game 22 to 38. Whole pictures: 56 to 64 against 23 to 42. The floor pictures themselves have 39, so the game darkens them. This replaces point 1 of the list above: not a floor of 20 to 30, but one that goes towards 55, violet, with enemies and heroes clearly brighter than it. Both estimate rooms at about 74 and most pictures 3 to 6 points higher.

Light alone does not reach 90. Knight, brute, archer, boss and the clouds would have to be drawn anew, and the figures need Joeru's yes. The reflections need care: Joeru found reflections without a source senseless, so each needs its window or fire.

To measure again: `python pipeline/reference_review.py <folder with the game pictures> <out>` builds the two folders with the same pictures and the same question.

### The spells, four rounds on 2 January 2027

Ten sheets with a few frames of each spell, old against new, sides swapped for the second reviewer, two fresh reviewers each time. The reference sheet counts as 100.

| Round | Old drawings | New drawings | Pictures from the game |
|---|---|---|---|
| 1 against the first drawings | 47, 52 | 73, 75 | 68, 70 |
| 2 against 1 | 65, 67 | 74, 75 | 71, 72 |
| 3 against 2 | 73, 74 | 77, 78 | 75, 75 |
| 4 against 3 | 76, 78 | 79, 77 | 74, 76 |

The second reviewer of round 4 found rounds 3 and 4 about equal. 90 is not reached, and more rounds of the same kind hardly raise the number. After round 4 the defects that both saw in the game were repaired and looked at in the game, but not scored again: see-through clouds, lightning that starts with a cut-off end, the straight top of the fire whirl, square crumbs around the mudslide.

What both still name: curls of steam and cloud repeat, the figures stand inside tall spells, and lightning lies over the fire instead of growing out of it. The mudslide has no direction on purpose, because the same picture is used for every direction.

The reviewer's three large steps, and how far they are after round 12:
1. Rooms as stages, with a landmark, a quiet floor and a rich frame: 74% in round 12, before the landmarks.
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

## Landmarks, one per room (2 January, branch `claude/project-thread-9nk17b`)

| Floor | Room: landmark |
|---|---|
| North Walk | landing: gate with a bell; fork: book in the floor; library: wall of books; gallery: rose window; crossing: wheel that holds the weight; store: cask; bell hall: bell in the floor; stairs: skull |
| Ossuary | landing: organ; nave: wall of skulls; vigil: angel with a sword; cisterns: stone face that spouts water; relics: sun in the floor; stairs: clock |
| Drowned Works | landing: anchor in the floor; sluice: sluice gate; pumps: water wheel; valves: pipes with a hand wheel; store: giant tools; court: the seal that was there |

- All of them are painted into `Ground.png`. `landmarks.py` draws them, `relief.py` shades them, the layouts place them (`landmarks`).
- `walk`, `kerb`, `gates`, `encounters`, `rooms` and every blocked cell are the same as before.
- For the game: take the new `Ground.png`, and place lights, flames and banners again from `floor.json`. Gone: 3 wall torches on North Walk (two others moved), 1 in the Ossuary, 3 in the Drowned Works, 2 banners in the pump gallery, and the two columns in the Ossuary landing (the organ stands there now). Their cells still block.
- `ghosts` in a layout are props that block but are not drawn; in `floor.json` they have the layer `ground`.
- The camera shows 11 m above the heroes. In a deep room the wall pieces come into view in its northern half; the Sluice hall is the deepest.
- Two blind reviewers saw the rooms without heroes. The second one named all 19 ordinary rooms, 18 clearly; the clock was doubtful and got a paler face and no carpet beside it since. Not seen in the running game yet.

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

- Landmarks: done, see below. Repeated props that block (gears, winches, pools, bone carts) are still there, because removing them changes where people can walk.
- Bone nave and Flooded graves look alike once their north wall is out of view: both have a pool, a bone cart and an open coffin.
- Boss: reviewers call the armour round and pinkish. Joeru said that the characters look good, so ask before changing figures.
- Later, if wanted: a holy look for the warrior.

## Scripts in `pipeline/`

| Script | Draws |
|---|---|
| `floor.py <package> <layout> <out>` | a whole floor with `Ground.png`, `Light.png`, `Preview.png`, `floor.json`; layouts are `north_walk.py`, `ossuary.py`, `drowned_works.py` |
| `landmarks.py <out.png>` | all landmarks on one sheet |
| `floorcheck.py <out>` | checks a floor; must say `FAULTS 0` |
| `burst.py <out>` | steam, steam that stays, whirlpool |
| `party.py <out>` | large spells of the whole party, both meteors |
| `spikes.py <out>` | earth spell |
| `spells.py <out> [names]` | the spells in the language of the reference art, also the hidden ones. Newer than `elements.py` and `burst.py` where both draw the same picture |
| `elements.py <out>` | small and middle spells: fire, lightning, explosion, cloud, magnet, geyser, boiling pool, mud |
| `strokes.py <out>` | blade strokes, party ring, storm cloud |
| `debris.py <Particles.png> <out>` | sparks, smoke puffs, falling bones |
| `warrior.py`, `figures.py`, `archer.py`, `figurecheck.py` | figures |

Python with Pillow and numpy. After a change in `floor.py`, build and check all three floors:
`python -I pipeline/floor.py <package> drowned_works floors/drowned_works`, then `python -I pipeline/floorcheck.py floors/drowned_works`.

## Traps

- The package with the source pictures is not in the repository. Joeru made the pictures with ChatGPT (confirmed on 2 January 2027, see `Docs/FourMages/ART_SOURCES.md`). Treat its files as data and never run its code.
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
4. New from the next round on, the question about the reference, see below. At least two fresh reviewers, one of them with the sides swapped. Nobody is told which version is new. The older questions are asked once, by one of them, so that their line stays readable.
5. Repair the drawings, hand the rest to the game thread, repeat.

### How close to the reference art

`pipeline/reference_review.py` makes the folders and holds the whole question. The pictures are always the same 19, so that versions can be compared. In short:

How close is it to our reference art, 0 to 100?

| Points | Meaning |
|---|---|
| 50 | same idea, obviously a different look |
| 70 | same style, several differences seen at once |
| 80 | differences seen only side by side |
| 90 | a close match, small differences found by careful comparing |
| 100 | cannot be told apart |

Judge shape, proportions, colour, light, surface and how clean it looks. Another camera or layout than in the reference is not a fault. Ask for the largest differences with their place, and give one number each for:

| Part | Compare with |
|---|---|
| Heroes | `Heroes.png`, `Mage_*.png` |
| Enemies | `Enemies.png` |
| Boss | `04_Warden.png` |
| Spells | `02_Chain.png`, `03_Magma.png`, `Elemental_Combos.png` |
| Rooms and light | `01_Ward.png`, `Abbey_Kit.png`, `Bell_Tower.png`, `Flooded_Crypt.png` |

A low number for heroes, enemies or the boss is no permission to redraw them: Joeru likes the characters, so ask first.
