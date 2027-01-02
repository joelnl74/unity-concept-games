# Art sources and licences

Every picture and font that did not start in this project is listed here. Add a row **before** you add a file.

- **Keep**: the licence allows selling the game with it.
- **Replace**: unknown source, or a licence that does not allow it. Playtests in our own group only, never in a public build, and never pushed to this public repository.
- **Confirm**: supplied by the project owner for the public playtests, but the licence is not written down yet.

**The pictures from the package "Ward Catacombs v2".** The project owner made them with ChatGPT and confirmed that on 2 January 2027. Before the game is sold, read OpenAI's terms for generated pictures once; nobody has done that yet.

Nearly everything else is drawn for this project. Some pictures come from PixelLab, whose terms leave the ownership with us. What else is not is CC0 (no conditions), MIT (keep the licence text) or OFL (a font may be shipped inside a game). Each licence was read on the source page on 1 January 2027.

| Used for | Source | Author | Licence | Status |
|---|---|---|---|---|
| The code that draws the spell effects | [pixelfx](https://github.com/patch-gg/pixelfx) | Patch, Hugo Duprez ([Sprite Fusion](https://www.spritefusion.com/pixel-art-vfx)), rehan-remade | MIT | Keep |
| Titles | [Jacquard 24](https://fonts.google.com/specimen/Jacquard+24) | The Soft Type Project Authors | OFL 1.1 | Keep |
| All other text | [Jersey 10](https://fonts.google.com/specimen/Jersey+10) | The Soft Type Project Authors | OFL 1.1 | Keep |
| The stone figures beside the courtyard door and the practice dummy, which were redrawn from the earlier pictures | [Dungeon Crawl 32x32 tiles supplemental](https://opengameart.org/content/dungeon-crawl-32x32-tiles-supplemental) | Dungeon Crawl Stone Soup artists | CC0 | Keep |
| The four rooms of the arena and the loose things in them | Generated with [PixelLab](https://www.pixellab.ai), then cleaned up, recoloured and partly redrawn for this project | | [PixelLab terms](https://www.pixellab.ai/termsofservice) of 30 October 2026: you keep the ownership and may use it commercially; not for training other models | Keep |
| The boss, the brute and the archer, since playtest 13 | From the package "Ward Catacombs v2", redrawn for this project | The project owner, with ChatGPT | See the note on the package above | Keep |
| The runner and the bomber, since playtest 13 | Drawn by our own code for this project. The runner from the side is traced from studies of the project owner | The studies: the project owner, with ChatGPT | As the package above | Keep |
| The four mages and the skeleton | Drawn for this project with Claude and PixelLab | | PixelLab terms, as above | Keep |
| The three dungeon floors: walls, door portals, floors, carpets, enemy stairs, water edges, columns and ivy (`Art/Floors/NorthWalk`), and the floors and pillar of the arena rooms | Drawn by our own code for this project | | Our own work | Keep |
| The three dungeon floors: doors, skull stair, open chest | From the package "Ward Catacombs v2", reworked with PixelLab | The project owner, with ChatGPT | See the note on the package above | Keep |
| The three dungeon floors: all other things, windows, banners, water texture, and the map layout | From the same package, colours or layout adjusted | The project owner, with ChatGPT | See the note on the package above | Keep |
| The warrior, his weapon effects and icons, the portraits, the frames and bars of the screen, the circle of the team-up | Drawn by our own code for this project | | Our own work | Keep |
| Moving flames, banners, water and the light below the windows (`Art/Floors/Animated`) | Flames and light drawn for this project; banners and water texture from the same package | Banners and water: the project owner, with ChatGPT | Flames and light: our own work. Banners and water: see the note on the package above | Keep |
| All sounds and music | Calculated by `Art/FourMages/sounds/build.py`, no recordings or samples | | | Keep |

The first playtest used more packs from OpenGameArt (mages, skeletons, spells by ansimuz and DevWizard). None of those pictures are in the game any more.

CC0 asks for no credit, but we name the artists in the credits anyway. The font licences are beside the fonts in `Assets/Games/FourMages/UI/Fonts`.

The MIT licence and notices of pixelfx are in `Art/FourMages/effects`, and go with every build.

How the art is made, and the commands to make it again: [ART_WORKFLOW.md](ART_WORKFLOW.md).
