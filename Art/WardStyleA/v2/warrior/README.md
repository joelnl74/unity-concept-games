# Warrior, Style A

Drawn by `../pipeline/warrior.py` from text grids and joints. No generated pixels and nothing from the package.

| File | What |
|---|---|
| `<colour>/<clip>_<S E N W>.png` | idle, walk, sweep, guard, slam, throw: frames side by side |
| `<colour>/spin.png`, `fall.png` | one for all directions; the last frame of fall stays |
| `glow/` | white mask around the weapon, same frames; tint with the element, draw over the body, one set for all colours |
| `cut/<S E N W around>.png` | white cut through the air, 4 frames of 112; tint with the element |
| `chain.png`, `chain_hook.png` | the flying chain to repeat between hand and enemy |
| `warrior.json` | cell, pivot, milliseconds, which frames hold |

Cell 96 with the pivot at (48, 72). This is the mages' cell of 64 with pivot (32, 56) and 16 free pixels on every side, because sword and hammer need the room. Scale, outline, light and cloth colours are those of the mages.

To change a pose, edit its numbers in `warrior.py` and run `python warrior.py ../warrior`.

Reviews by independent reviewers: 75, then 82 of 100. The defects of the second review are repaired; not scored again yet.
