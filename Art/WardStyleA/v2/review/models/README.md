# Every figure against our own reference art

2 January 2027. Goal: 90 of 100 from two independent reviewers, and a win over the old version in a blind comparison. **No figure reached 90.** Every new version won its comparison, so the new sheets replace the old ones.

Scale: 50 same idea, 70 same style with several differences, 80 only side by side, 90 close match. Each round had fresh reviewers. Scores differ up to 5 points between reviewers, so a smaller difference is not progress.

| Figure | Before (1 reviewer; the last three again in every round) | After round 1 | After round 2 | After round 3 (2 reviewers) | Blind, old against new | Picture |
|---|---|---|---|---|---|---|
| Boss | 65 | 80, 82 | 83, 81 | **83, 82** | new, 4 of 4 | [Boss](Boss.png) |
| Brute | 61 | 75, 74 | 77, 80 | **82, 79** | new, 4 of 4 | [Brute](Brute.png) |
| Archer | 45 | 73, 73 | 76, 77 | **79, 77** | new, 4 of 4 | [Archer](Archer.png) |
| Skeleton | 61 | 67, 66 | 64, 66 | **71, 71** | new, 4 of 4 | [Skeleton](Skeleton.png) |
| Blue mage | 76 | 86, 85 | 83, 84 | **81, 84** | new, 4 of 4 | [blue](blue.png) |
| Green mage | 64 | 80, 79 | 80, 79 | **80, 83** | new, 4 of 4 | [green](green.png) |
| Violet mage | 72 | 81, 83 | 79, 77 | **79, 83** | new, 4 of 4 | [violet](violet.png) |
| Orange mage | 67 | 79, 78 | 77, 82 | **75, 80** | new, 4 of 4 | [orange](orange.png) |
| Warrior | 55, 57, 56, 54, 57, 56 | 83, 80 | 84, 78 | **80, 80** | new, 6 of 6 | [Warrior](Warrior.png) |
| Bomber | 69, 69, 68, 70, 73, 69 | 76, 75 | 80, 78 | **80, 74** | new, 6 of 6 | [Bomber](Bomber.png) |
| Runner | 60, 62, 61, 61, 62, 58 | 77, 73 | 76, 80 | **79, 73** | new, 8 of 8 | [Runner](Runner.png) |

Blind comparison: each reader saw the reference with versions A and B, enlarged and at playing size on a real game floor, without being told which was new. Two readers judged round 3 of the enemies and round 2 of the mages, two other readers the final sheets. At playing size the win was only slight for blue, violet, brute and partly orange and boss. One reader noted that the versions share a style, so the order did not hide everything.

After the last scores the enemies got small repairs: a closed outline on the boss, a darker bell fill where the raised arm was, a mark on the skull, a strap on the archer. The last two blind readers saw these; they were not scored again. The mages gained nothing measurable after round 1.

## Warrior, runner and bomber

- The warrior is measured against the knight with the lion shield in `references/Heroes.png`. That knight has no weapon; ours keeps sword and hammer.
- Runner and bomber are measured against two studies of the project owner, made with ChatGPT. The studies are not in this repository. The side views of the runner were traced from seven of their frames at game size, in our own palette; skull, spikes and claws are drawn by hand. Those seven small frames are not in this repository either, so `critters.py` can only be run by somebody who has them (variable `CRITTERS` names the folder). Everything of the bomber is drawn by the script. The pictures here show only before and after.
- After the last score the runner's wind-up was drawn again, because readers saw the old one sooner: a raised claw from the side, arms high and wide from the front and back. Two readers each now find the new one clearer. The fallen warrior was also repaired after his second score.

## On a brighter floor

The floor of the game becomes brighter later. Two readers compared old and new on a floor of brightness 55 of 255. They chose the new brute, archer, boss, skeleton, green, orange and violet mage. They narrowly preferred the old blue mage, because he was lighter. His robe is lighter now, and two new readers chose the new one on both floors. Warrior and bomber win there as well. The runner wins overall, but his violet cloth comes close to the colour of that floor: one of six readers found the old one easier to see there.

Boss against `references/04_Warden.png`, blind: new 82 and 86, old 56 and 58.

## What still costs most points

- Warrior: the plates on arms and legs are simple, the lion is a rough shape, the cape is stiff.
- Runner: short body, thick limbs; from behind the skull is a flat cap.
- Bomber: straight arm and short legs in the side walk; the skull is rather large and pale.

- Mages: in the side walk the robe is a closed bell with a dark hook mark; the reference has a loose sleeve, a belt and a hem swept back. Wands are thin.
- Boss and brute: the legs are hard to read in the side walk; two strike frames are nearly equal.
- Archer: from behind, the shot has no visible string or arrow.
- Skeleton: the skull is too large, the ribs are too level, front and back are stiff, and the mark on the back of the skull can read as an eye.

## Changes a player can notice

- The warrior has a visor slit instead of glowing eyes, a lion shield instead of a cross, steel on his chest instead of a tunic, and he is 4 pixels taller. His hands are 2 pixels higher: look at the start of the flying chain in the game. The four portraits follow the helmet.
- The runner's cloth is violet instead of blue grey. The bomber lifts his bomb forward instead of overhead when seen from the side.

- The brute has no horns and the archer no skull face any more, as in the reference. Both have other proportions.
- The boss's chain hangs from the bell and its ball is bronze.
- The green hat tip hooks down, as in the reference. `ART_STYLE.md` says it turns up: one of the two has to change.
- The wand tip in the casting frames moved a few pixels. Spells that start at a fixed point should be looked at in the game.

All judging was on still pictures. Nothing was tested in Unity or in motion.

## Files

Names, sizes, frame order and pivots are as before. `Boss.png` was already 2080 pixels wide and still is.
Rebuild: `python pipeline/models.py <out>` (boss, brute, archer, skeleton) and `python pipeline/mages.py <out>`, `python pipeline/critters.py <out>` (runner, bomber) and `python pipeline/warrior.py <out>`; check with `pipeline/figurecheck.py` and `pipeline/magecheck.py`. Poses are in `figures/models/`.
The `.aseprite` files of the mages, `Art/WardStyleA/pipeline/build.py` and `pipeline/skeleton.py` still hold the older drawings. Running those two scripts brings the old figures back.
Boss, brute and archer go back to the package. The project owner confirmed on 2 January 2027 that it was made with ChatGPT; it is still undecided whether its source pictures may be published.

## Candidates

Newer, unjudged versions are in [`v2/candidates`](../../candidates/README.md). The scores on this page do not apply to them.
