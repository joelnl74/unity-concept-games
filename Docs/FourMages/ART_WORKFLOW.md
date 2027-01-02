# How the pixel art is made

How we make a sprite or an effect, and why in this order. The rules every picture has to follow are in [STYLE.md](STYLE.md).

## The steps

1. **Freeze the rules first.** Size, palette, light, outline and brightness are numbers in `STYLE.md`. A picture that breaks one is wrong, however nice it looks by itself.
2. **Look at references, never trace them.** Compare screenshots of good games for one question at a time: how bright is the floor, how large is a hero. References never go into this public repository.
3. **Silhouette.** Draw the figure in one colour at real size. If you cannot tell who it is, colour will not help.
4. **Colour and light.** Three to five tones per material from the palette. No soft shading, no lone pixels.
5. **Movement.** Few clear poses. Check them side by side as a strip, then moving.
6. **Effects as code.** Write the effect with [pixelfx](https://github.com/patch-gg/pixelfx), render all frames, look, correct, render again.
7. **Test it in the game.** With a hundred skeletons, real light and the on-screen info. Most problems of this pass could only be seen there.
8. **After a generator, always a clean-up round by hand.** Bring the colours to our palette, line up the feet, draw the outline again, take out loose pixels, mend hands and faces. Then look at it again in the game.
9. **Somebody else looks.** A reviewer who did not make it gets a neutral set of pictures and answers questions ("where is your mage?", "what is about to hit you?"). No points: they say nothing. A word from a player counts for more than a reviewer.

## Tools

| Tool | Used for | Licence |
|---|---|---|
| [Aseprite](https://www.aseprite.org) with the `aseprite-ai-artist` plugin | Editing and checking figures | Own licence each |
| [pixelfx](https://github.com/patch-gg/pixelfx), commit `5294518` | All spell effects | MIT |
| [PixelLab](https://www.pixellab.ai/docs) | Large figures that move (the boss), and many designs to choose from. Small figures are drawn here, so that the body stays exactly the same in every frame | Own terms, see [ART_SOURCES.md](ART_SOURCES.md) |
| Python with Pillow | Figures, courtyard, interface | Open source |

Looked at and not installed: [pixel-plugin](https://github.com/willibrandon/pixel-plugin) and [OpenScale](https://github.com/OpenScaleOrg/Aseprite-Plugin) (do what we already have), [aseprite-mcp by HaktanSaglam](https://github.com/HaktanSaglam/aseprite-mcp) (licence forbids selling).

Where the method comes from: [How to make good pixel art effects with Claude](https://www.spritefusion.com/blog/how-to-make-good-pixel-art-effects-with-claude), [a test of pixel art skills](https://sokolinski.com/skille/en/claude-skills/pixel-art) and [codixel](https://github.com/mankidev/codixel).

## Making the pictures again

Everything is in `Art/FourMages`. Run from the repo root and copy the result to `Assets/Games/FourMages/Art`.

| Folder or file | Makes | Command |
|---|---|---|
| `Art/WardStyleA` on the branch `claude/project-thread-k7cb6h` | All enemies, the boss, the four rooms, doors, signs, pillars, gravestones and torches in Style A. The finished set is in `final/enemies` and `final/rooms` | see `pipeline` there |
| `sounds` | All sounds and music | `py Art/FourMages/sounds/build.py Assets/Games/FourMages/Audio` |
| `rooms/lights` | No pictures: where each light, lantern, raven, ghost light, flag and piece of water stands, in metres from the middle of the room | |
| `mages` | The four mages in Style A and their faces in the HUD | `py Art/FourMages/mages/build.py Assets/Games/FourMages/Art` |
| `warrior` | The four warriors and the glow of their weapons, from the strips in `Art/WardStyleA/v2/warrior` on the art branch | `py Art/FourMages/warrior/build.py <folder with the strips> Assets/Games/FourMages/Art` |
| `characters` | The marks. Everything else it makes is the old style | `py Art/FourMages/characters/scripts/build.py <output>` |
| `figures` | The old figures, no longer in the game | `py Art/FourMages/figures/build.py <output> <folder with the current pictures>` |
| `rooms` | The old rooms, no longer in the game | `py Art/FourMages/rooms/build.py <output> <folder with the current pictures>` |
| `places` | The old courtyard, and what is still in use: lanterns, ravens, ghost lights, flags, water, rune circles, warnings, interface, particles | `py Art/FourMages/places/make_places.py Art/FourMages/Sources <output>` |
| `effects` | All 42 effect strips | `node Art/FourMages/effects/build.mjs`, see the top of the file |
| `extras.py` | Light beam, gate light, light on a mage who appears, mist, warning lines and sign | `py Art/FourMages/extras.py <folder with WarningFloor.png> <output>` |
| `make_art.py` | Element icons, shadow | `py Art/FourMages/make_art.py` |

The `.aseprite` files are for drawing by hand. The scripts do not read them: after a change by hand, export the picture yourself and say so here. The brute is darker in its `.aseprite` file than in the game, because `build.py` lightens it at the end.
