# Ward • Style A | Gothic pixel art | 1.1
Style A is selected. The following production settings are starting values for the Unity prototype. Record tested changes in DECISIONS.md. Keep this guide and the original references versioned.

## What wins when references differ
1. Follow the game plan for mechanics and the project’s existing import conventions. The approved look is 2D, high orthographic, with axis-aligned rooms and visible wall faces.
2. Use 01_Ward for scale, floor contrast, horde density and lighting. Use 02_Chain for the mixed party and 03_Magma for paired attacks. 04_Warden establishes boss proportions. HUDs are illustrative.
3. Use Mage_* sheets for garment shapes and poses, Heroes for mixed equipment, Enemies for windups, Abbey_Kit for modules and Elemental_Combos for spell shapes. Flooded_Crypt and Bell_Tower are exploration. All images live in references/ and have .png extensions.
4. These enlarged AI concepts vary in detail, angles and measurements. Rebuild clusters at native resolution. Never slice them as production atlases, trace defects, sample glow as cloth or infer frame counts from them.

## Gameplay read
At a glance find yourself, the next danger and the next marked target. In a busy room, reserve the brightest outlines for an active combo, draw a white chevron over the local hero, and keep enemy warning shapes legible above floor effects. Test one crossing and one overlap. Provide a short backup shape for each element even in monochrome. Enemy targeting lines and cones use red. Tone down burgundy banners and reflections behind hazards.

## Scale and draft export contract
- 16 px tile, 16 pixels per unit if compatible with the project. Start with a 32 px standing silhouette including hat, allowing 30–34 in idle. A padded 64 × 64 transparent cell gives room for the wand. Proposed foot anchor (32,56) from top left at the ground line, equivalent to Unity normalized (0.5,0.125). Never crop each frame differently. Store pivots explicitly.
- Compare 640 × 360 at 3× on 1080p with a wider 32/432 = 7.4% framing at 768 × 432. The latter scales at 2.5× on 1080p, so check pixel shimmer. For integer 3× output try a 27–28 px silhouette at 360 high instead. Choose one scale for the whole room after testing. Boss roughly three hero heights, skeleton roughly two thirds. No mixed pixel sizes.
- Use point sampling, no mipmaps for fixed-scale sprites and lossless test imports. Check project settings before changing anything. Separate shadows, particles, chevrons and light masks from opaque character pixels.
- Draft clips per facing S/E/N/W: idle 4 at 140 ms, walk 6 at 90 ms, cast 3 at 60/80/120 ms. Fire on input. Keep contact foot planted during its hold. Preserve hand and shield sides when mirroring: the wand stays in the same hand in all facings, the near arm catches the light, the far arm and far boot are one value darker, and west is never a plain mirror of east. Give windups a clear silhouette. In a cast the wand is visible outside the robe outline in every facing, the sleeve reaches no more than about 16 pixels from the foot anchor, and frame three is the way back to idle and never reaches further than frame one. In a walk no two frames have the same pixels below the belt, and the boot behind is one value darker.

## Pixel grammar
One dark aubergine contour where it separates objects, connected two-to-five-pixel folds, limited internal lines. Three to five values per material. Upper-left cool key, narrow warm edge near torches. Use sharp steps, simplify buckles before shrinking hat or weapon. No gradient wash on the sprite, noise dithering, smooth antialiasing or painted ground shadows. No enclosed transparent gap of 12 pixels or fewer, and no cloth pixel without a cloth neighbour. Warm candle pools and cold stained glass live on separate scene layers. Dark quiet central flagstones, detail at doorways and wall edges.

## Cast
Four mages share one base and can cast every element. Colour identifies the player. Use a black face, two cream eye pixels or short bars from front, two short bars from the side, one pixel apart and close to the facing edge, none from back. Consistent short wand, belt, wide sleeves and boots. Distinguish violet by its bent crown. Blue has a swept brim: its front or right end sits at least three pixels higher than the other end, in every facing. Green has an upturned tip, also where its sheet shows the tip hooking down. Orange has a cone that widens into the band, with a high curl that hangs open, from the front on the opposite side from the other three. Prioritize group consistency over any extra sheet ornament.
Mixed roles are an optional gameplay study. Blue mage, green plumed tank with broad gold lion shield, orange scarf swordsman with silver blade, violet hood and bow. Dark iron foe uses a muted wine cape and cross shield. Cultist is burgundy. Boss has a cracked bell helm and chained clapper.

## Palette anchors
Stone #14121F #2A2838 #4A4A5C #7C7B8A. Wood and candle #6B3F2A #E8A33D. Fire #FF7A2F flame, Water #3FA9F5 drop, Storm #B884FF bolt, Earth #8CC152 shard. Warning only #E5263C. These are anchors, not an exhaustive palette. Robes sit below spell intensity: light robe values are blue #3F6AE6, green #70AC34, orange #EA7416. Use the supplied GPL as a starting swatch set.

## Combination sheet, row by row
- Fire + Water → steam curls. Fire + Storm → one Blast at one point. The sheet separates the sparks, so merge their origins in play.
- Fire + Earth → magma crack. Water + Storm → arcs link wet targets only.
- Water + Earth → mud with low ripples. Storm + Earth → Lodestone pulls stones inward.
Show setup, reaction and fade separately. Keep friendly effects quieter without obscuring a teammate’s mark. Leave dodge paths visible.
