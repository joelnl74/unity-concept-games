# Style rules of Four Mages

Top-down 3/4 pixel art, dark fantasy, 16 pixels = 1 metre, screen 640x360 shown 3 times as large. Up to 170 skeletons, four mages.
The player has to find their own mage, the red warnings and the marks within a second. So: quiet floor, mid-tone crowd, bright heroes, and the brightest pixels only in a spell that lands.

Palette (40). Use these; a step between two of them is fine inside an effect, nowhere else.
- Floor 0d0b14 (void) 1c1a2b 2b2a40 3d3c55; stone 4f4a63 6f6678; brick 5a3b3a; moss 2f4a3c
- Outline and eyes 1a1226 (never pure black)
- Bone a79fae d9d0c4, highlight f3ead6 (at most 5% of the pixels), shadow 6f6678
- Robes: You (violet) 5c2782 8c38bc b05ce4; Ember (orange) 8c3412 c85414 ea7416; Brook (blue) 22357f 2f52c4 3f6ae6; Flint (green) 2f5a26 4c8a2c 70ac34; outline of the mages 1a0c22
- The same four on screen (rings, bars, names), lighter, so they stand apart from the elements: d08cff ff9a4a 7c9cff 9cdc58
- Archer hood 7a3a44 (a dull maroon, so that it does not look like a warning)
- Fire 7a1c1c de4a20 ff9420 ffe08a; Water 1f3a8a 2f8cf0 9fdcff; Storm 4a1f7a b884ff f4e6ff; Earth 3d5a2a 6f9c3a c8e67a
- Gold d6a848; danger e0203a (ONLY for an attack that is about to land); ffffff only a flash of one or two frames, and UI

Only in the rooms, never on figures:
- Graveyard: ground 0c1216 131f24 19292c 1e3235; path 283e3f 314a4a; stone 2d4747 3f5f5c 5f8683 9ccabd; water 1f4547 3a6b66 6fc4bd; castle 1a1e2e 272c42 343b54 4d5873
- Chapel: glass blue 1f3a8a 2f6fd0 7fc0f4, violet 4a1f7a 7a50c8 b894f4, rose 6b2f63 b04f8c f09ac0, amber 7a3a1c c8782c ffd07a, teal 1d4a5c 2f8f96 7fe0cc; cloth 43203a 6b2f4c 93456a; pews 2a1c27 46292f 7d5347
- Boss hall: iron 14131f 262537 3a3a50 5c5f7a; bronze 261d29 3b2d37 57423c 7a5d3e b08a46

Light from the top left. Outline 1 px, outside only. No half-transparent pixels in figures. No noise, no lone pixels, no gradients in many tiny steps.
Brightness on screen (0-255): open floor about 55 and violet, up to 75 between two fires. Averages of whole figures: enemies 85-100 and at least 1.5 times the floor, heroes 95-110 and at least 1.7 times the floor, the boss about 95. Only directly between two fires less is allowed. Lingering clouds 50-80, core of a hit above 220 for two frames at most. Measure it in the running game with `tools/Brightness.cs`.

Three numbers decide this. `NorthWalkLighting.asset`: the moon over everything, so the floor. `FigureLit.mat`, `BossLit.mat`, `HeroLit.mat`: between which shares of their own colours figures stay. `SpriteLit.mat`: how far fires may brighten a room, from where bright things are held back so that they do not compete with a skeleton, how dark the cool stone of walls stays so that windows and fires glow (`Pale`), and how dark joints and corners stay. No colour goes past full, so a violet robe does not turn pink in bright light.
Light: a spell that matters has its own light. It throws the shadow of every figure beside it, and the moon steps back for a moment (at most once per 1.6 seconds). Idea: [Octopath Traveler](https://www.unrealengine.com/en-US/spotlights/octopath-traveler-s-hd-2d-art-style-and-story-make-for-a-jrpg-dream-come-true). Warnings stay unlit, so they are as bright in the dark.
Each room has one mood: courtyard moonlit purple, graveyard cold green, chapel coloured glass, boss hall bronze and lilac. Its doors, signs and light carry that mood; its floor keeps the brightness above.
Things on the floor stand still and dark, no higher than 72 pixels, and turn faint while a mage is behind them.
Casting: the body leans, one short arm points where the mage aims, the other stays down. Arms never longer than half the body. The wand is part of the picture and always in the left hand; a small light sits at its tip (`WandTip.cs`). Each mage has its own hat shape: bent crown, high curl, swept brim, upturned tip.
Everything is drawn at the size it is used. Nothing gets scaled in the game.

## The abbey rooms (North Walk, Ossuary, Drowned Works)

The bell boss, the shield brute and the archer are the example for everything, rooms and props too. That means: one lit side at the upper left, deep violet shadow on the whole right side, chunky hard clusters, worn edges.

- Walls: mauve stone with a warm rose edge, olive ivy. Floor: cooler and bluer than the walls. Carpets: dark wine, so that they stay far from warning red. Metal: bronze and blackened iron, no yellow brass. Wood: violet brown.
- The wall layer behind the rooms stays behind: no lit windows, little contrast, no dense bars, and it sinks into the dark away from the room. Lit windows there look like rooms you can reach (`tools/rooms/behind.py`).
- Water: every pool, spout and fall uses the one material in `Art/Water.shader`, with a small map per place (falls or stands, foam, light). The water wheel and its water turn together. Never draw water into `Ground.png`.
- Wet stone round the water: two darker, bluer steps and nothing else. Painted glints and reflections read as noise, in groups even as runes. No puddles (in the game a puddle is a spell) and no stripes along the joints (they look like a fault of the screen).
- Inlays in the floor tell places apart: sun, moon, bell, anchor. They look like worn inlay, in one muted bronze, at the brightness of the floor. An inlay must make sense in an abbey; the open book did not.
- Window light falls in slanted shapes from real windows only, and grows weaker towards its far end.
- Under every loose thing lies a contact shadow, under every fire a short reflection that stops at the edge of the floor.
- Scripts and how to run them: `tools/rooms/README.md`.

## Where objects stand

Agreed by the owner on 2 January 2027. Why, the sources and every object: [ROOM_OBJECTS](ROOM_OBJECTS.md).

1. One room tells one sentence: what it was for, and what happened here.
2. One place to look at first, the landmark. No loose object competes with it.
3. One scene of three to five things at the landmark or a wall. The other corners stay empty.
4. Every object answers "who put me here, and why". No answer, no object.
5. Things stand where they are used, otherwise against a wall.
6. A light lights something. Fires in pairs stand at the same height.
7. The fight comes first: the middle, doors, side stairs and floor signs stay free.
8. About 70% of a picture is calm.
9. Every kind of room has its own things, and no group comes back in the same form.
10. A broken thing shows what broke it.
