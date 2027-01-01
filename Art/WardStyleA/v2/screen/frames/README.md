# Interface frames, Style A

Made by `pipeline/frames.py`. One pixel is one game pixel, so scale by 3, point filter, no compression. `frames.json` has sizes and slice widths (0 means: fixed size, do not stretch).

| Picture | Use |
|---|---|
| `KeyFrame`, `KeyFrameOn` | one per weapon or spell, 26 x 26, the 16 x 16 icon at 5, 5. `On` while pressed or ready |
| `KeyCap`, `KeyCapWide` | the key under its frame, overlapping it by 4 pixels. `Wide` (slice 4) for longer names |
| `Rune`, `RuneOn`, `RuneLink` | the three slots in the middle, with the link between them |
| `BossBar` | 282 x 15, fixed size. The health lies at 15, 5 and is 252 x 5. Keep the name above it |
| `Title` | pointed plate, slice 18 left and right, height fixed: room name, combination name |
| `Panel` | slice 8: help box, party, recipes, boons, results |
| `HealthBar`, `HealthFill` | slice 3; the fill is grey, tint it with the player colour |

Use the gothic letter (Jacquard) for every heading: boss, room, combination, panels. The pixel letter stays for everything that is read quickly.
