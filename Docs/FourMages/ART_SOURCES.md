# Art sources and licences

Every picture and font that did not start in this project is listed here. Add a row **before** you add a file.

- **Keep**: the licence allows selling the game with it.
- **Replace**: unknown source, or a licence that does not allow it. Playtests in our own group only, never in a public build, and never pushed to this public repository.

**To replace now: nothing.** Nearly everything is now drawn for this project. The boss comes from PixelLab, whose terms leave the ownership with us. What else is not is CC0 (no conditions), MIT (keep the licence text) or OFL (a font may be shipped inside a game). Each licence was read on the source page on 1 January 2027.

| Used for | Source | Author | Licence | Status |
|---|---|---|---|---|
| The code that draws the spell effects | [pixelfx](https://github.com/patch-gg/pixelfx) | Patch, Hugo Duprez ([Sprite Fusion](https://www.spritefusion.com/pixel-art-vfx)), rehan-remade | MIT | Keep |
| Titles | [Jacquard 24](https://fonts.google.com/specimen/Jacquard+24) | The Soft Type Project Authors | OFL 1.1 | Keep |
| All other text | [Jersey 10](https://fonts.google.com/specimen/Jersey+10) | The Soft Type Project Authors | OFL 1.1 | Keep |
| The stone figures beside the courtyard door and the practice dummy, which were redrawn from the earlier pictures | [Dungeon Crawl 32x32 tiles supplemental](https://opengameart.org/content/dungeon-crawl-32x32-tiles-supplemental) | Dungeon Crawl Stone Soup artists | CC0 | Keep |
| The boss, the four rooms and the loose things in them | Generated with [PixelLab](https://www.pixellab.ai), then cleaned up, recoloured and partly redrawn for this project | | [PixelLab terms](https://www.pixellab.ai/termsofservice) of 30 October 2026: you keep the ownership and may use it commercially; not for training other models | Keep |
| The four mages and all other enemies | Drawn for this project with Claude and PixelLab | | as above | Keep |
| The North Walk: walls, door portals, floors, carpets, enemy stairs, water edges, columns and ivy (`Art/Floors/NorthWalk`), and the floors and pillar of the arena rooms | Drawn by our own code for this project | | Our own work | Keep |
| The North Walk: doors, skull stair, open chest | From the package "Ward Catacombs v2" supplied by the project owner, reworked with PixelLab | | Licence and maker not stated in the package | Confirm or replace before a public release |
| The North Walk: all other things, windows, banners, water texture, and the map layout | From the same package, colours or layout adjusted | | Licence and maker not stated in the package | Confirm or replace before a public release |
| All sounds and music | Calculated by `Art/FourMages/sounds/build.py`, no recordings or samples | | | Keep |

The first playtest used more packs from OpenGameArt (mages, skeletons, spells by ansimuz and DevWizard). None of those pictures are in the game any more.

CC0 asks for no credit, but we name the artists in the credits anyway. The font licences are beside the fonts in `Assets/Games/FourMages/UI/Fonts`.

The MIT licence and notices of pixelfx are in `Art/FourMages/effects`, and go with every build.

How the art is made, and the commands to make it again: [ART_WORKFLOW.md](ART_WORKFLOW.md).
