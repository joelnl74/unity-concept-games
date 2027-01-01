# Art sources and licences

Every picture and font that did not start in this project is listed here. Add a row **before** you add a file.

- **Keep**: the licence allows selling the game with it.
- **Replace**: unknown source, or a licence that does not allow it. Playtests in our own group only, never in a public build, and never pushed to this public repository.

**To replace now: nothing.** Everything below is CC0 (no conditions) or OFL (a font may be shipped inside a game). Each licence was read on the source page on 1 January 2027.

| Used for | Source | Author | Licence | Status |
|---|---|---|---|---|
| Mages, recoloured per player | [Mages Rework](https://opengameart.org/node/76967) | AntumDeluge, after Sollision | CC0 | Keep |
| Skeletons | [Skeletons Rework](https://opengameart.org/node/83067) | AntumDeluge, after artisticdude | CC0 | Keep |
| Fire, water and storm in the air, splash | [Pixel Art Spells](https://opengameart.org/content/pixel-art-spells) | DevWizard | CC0 | Keep |
| Fire, storm and earth impacts | [Gothicvania Magic Pack 9](https://opengameart.org/content/gothicvania-magic-pack-9) | ansimuz | CC0 | Keep |
| The Blast explosion | [Gothicvania Church Pack](https://opengameart.org/content/gothicvania-church-pack) | ansimuz | CC0 | Keep |
| Floor, moss, walls, torches, statues, flying rock, magma, mud, steam | [Dungeon Crawl 32x32 tiles supplemental](https://opengameart.org/content/dungeon-crawl-32x32-tiles-supplemental) | Dungeon Crawl Stone Soup artists | CC0 | Keep |
| Candles, cage and skulls by the wall | [Misc dark fantasy scenery](https://opengameart.org/content/misc-dark-fantasy-scenery-sprites) | ETTiNGRiNDER | CC0 | Keep |
| Titles | [Jacquard 24](https://fonts.google.com/specimen/Jacquard+24) | The Soft Type Project Authors | OFL 1.1 | Keep |
| All other text | [Jersey 10](https://fonts.google.com/specimen/Jersey+10) | The Soft Type Project Authors | OFL 1.1 | Keep |
| Particles, rune circle, marks, health bars, frames, mist, element icons, staff, shadows | Made for this project | | | Keep |

CC0 asks for no credit, but we name the artists in the credits anyway. The font licences are beside the fonts in `Assets/Games/FourMages/UI/Fonts`.

Allowed to use is not the same as final: these packs come from different artists, so the style is a test, not the finished look.

## Changing the art

The untouched sources are in `Art/FourMages/Sources`. `Art/FourMages/make_art.py` recolours and cuts them into the sprites in `Assets/Games/FourMages/Art`. Run it from the repo root (needs Python with Pillow):

```
py Art/FourMages/make_art.py
```
