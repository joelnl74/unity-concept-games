# Style rules of Four Mages

Top-down 3/4 pixel art, dark fantasy, 16 pixels = 1 metre, screen 640x360 shown 3 times as large. Up to 170 skeletons, four mages.
The player has to find their own mage, the red warnings and the marks within a second. So: quiet floor, mid-tone crowd, bright heroes, and the brightest pixels only in a spell that lands.

Palette (40). Use these; a step between two of them is fine inside an effect, nowhere else.
- Floor 0d0b14 (void) 1c1a2b 2b2a40 3d3c55; stone 4f4a63 6f6678; brick 5a3b3a; moss 2f4a3c
- Outline and eyes 1a1226 (never pure black)
- Bone a79fae d9d0c4, highlight f3ead6 (at most 5% of the pixels), shadow 6f6678
- You 6b5a5e b89f7c fff1b8; Ember 6b2f63 c25a9a ff9ac8; Brook 1d4a5c 2f9a9c 5ff0d8; Flint (rust) 5a2a2e a8583a e8955a
- Fire 7a1c1c de4a20 ff9420 ffe08a; Water 1f3a8a 2f8cf0 9fdcff; Storm 4a1f7a b884ff f4e6ff; Earth 3d5a2a 6f9c3a c8e67a
- Gold d6a848; danger e0203a (ONLY for an attack that is about to land); ffffff only a flash of one or two frames, and UI

Light from the top left. Outline 1 px, outside only. No half-transparent pixels in figures. No noise, no lone pixels, no gradients in many tiny steps.
Brightness on screen (0-255): floor median 30-45, skeletons 90-140, heroes 120-170, lingering clouds 50-80, core of a hit above 220 for two frames at most.
Light: a spell that matters has its own light. It throws the shadow of every figure beside it, and the moon steps back for a moment (at most once per 1.6 seconds). Idea: [Octopath Traveler](https://www.unrealengine.com/en-US/spotlights/octopath-traveler-s-hd-2d-art-style-and-story-make-for-a-jrpg-dream-come-true). Warnings stay unlit, so they are as bright in the dark.
Everything is drawn at the size it is used. Nothing gets scaled in the game.
