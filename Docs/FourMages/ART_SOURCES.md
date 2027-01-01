# Art sources and licences

Every picture and font that did not start in this project is listed here. Add a row **before** you add a file.

- **Keep**: the licence allows selling the game with it.
- **Replace**: unknown source, or a licence that does not allow it. Playtests in our own group only, never in a public build, and never pushed to this public repository.

**To replace now: nothing.** Nearly everything is now drawn for this project. The boss comes from PixelLab, whose terms leave the ownership with us. What else is not is CC0 (no conditions), MIT (keep the licence text) or OFL (a font may be shipped inside a game). Each licence was read on the source page on 1 January 2027.

| Used for | Source | Author | Licence | Status |
|---|---|---|---|---|
| Statues by the gate, the practice dummy, the torches | [Dungeon Crawl 32x32 tiles supplemental](https://opengameart.org/content/dungeon-crawl-32x32-tiles-supplemental), recoloured | Dungeon Crawl Stone Soup artists | CC0 | Keep |
| The code that draws the spell effects | [pixelfx](https://github.com/patch-gg/pixelfx) | Patch, Hugo Duprez ([Sprite Fusion](https://www.spritefusion.com/pixel-art-vfx)), rehan-remade | MIT | Keep |
| Titles | [Jacquard 24](https://fonts.google.com/specimen/Jacquard+24) | The Soft Type Project Authors | OFL 1.1 | Keep |
| All other text | [Jersey 10](https://fonts.google.com/specimen/Jersey+10) | The Soft Type Project Authors | OFL 1.1 | Keep |
| The boss (`Boss`, `BossFall`) | Generated with [PixelLab](https://www.pixellab.ai), then cleaned up, recoloured and partly redrawn here | | [PixelLab terms](https://www.pixellab.ai/termsofservice) of 30 October 2026: you keep the ownership and may use it commercially; not for training other models | Keep |
| Archer and bomber | Drawn for this project with Claude, after choosing a design from PixelLab pictures | | as above | Keep |
| Mages, skeletons, all rooms and surroundings, all effect pictures, marks, interface, icons, particles | Made for this project with Claude | | | Keep |

The first playtest used more packs from OpenGameArt (mages, skeletons, spells by ansimuz and DevWizard). None of those pictures are in the game any more.

CC0 asks for no credit, but we name the artists in the credits anyway. The font licences are beside the fonts in `Assets/Games/FourMages/UI/Fonts`.

The MIT licence and notices of pixelfx are in `Art/FourMages/effects`, and go with every build.

How the art is made, and the commands to make it again: [ART_WORKFLOW.md](ART_WORKFLOW.md).
