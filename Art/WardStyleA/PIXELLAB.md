# PixelLab trials and Aseprite cleanup
Use these as semantic prompts. Inspect live tool names, accepted sizes, reference inputs and available controls first. Avoid copying prose into enum fields. Prefer a single direction and one candidate while exploring. Keep the same seed if supported for one-variable comparisons. Reuse existing character IDs. Never resubmit a queued job. Keep the baseline and actual cost in the revision log.

## A | Make a master pose
Choose character generation, elevated top-down RPG view with visible face and hat crown, south facing, transparent, low detail, clean dark outline and restrained shading. Aim for a 32 px subject inside a padded 64 px square. If output fills the canvas, try a smaller native generation then pad in Aseprite. View Mage_Violet and 01_Ward. Do not feed the full contact sheet into a single-character rotation tool.

> One compact violet wizard, standing facing camera, oversized bent pointed hat with wide brim and tiny brass buckle, black shadow under brim with two ivory eye dots, broad sleeves, short violet robe, brown wand in right hand, dark boots, crisp plum outline, three violet values, upper-left light, readable at 32 pixels.

Optional exclusions when supported: text, scenery, cast shadow, glow, facial anatomy, beard, complex jewellery, thin noise, blur, multiple figures.
Alternative prompt if overloaded: “Tiny purple wizard, large hooked hat, two cream dots under brim, short wand, wide sleeves, dark pixel contour.” Compare by silhouette at 1×.

## B | Derive rotations and variants
Use a cleaned single transparent pose as the rotation source. Set its actual facing. Request cardinal rotations. Lock face and equipment in Aseprite. If a direction drifts, repair just that pose. Use a palette swap on cloth only. Try these prompts for selective redraws when needed.
- Blue: “Keep the same stance, eye spacing and wand. Cobalt robe and gently swept blue brim. Preserve brass trim.”
- Green: “Leaf green robe, slightly raised hat point, same feet and sleeves. Preserve belt and shadow face.”
- Orange: “Amber orange cloth and taller curled crown, dark brown boots, same stance. No flame particles.”
Keep the neutral idle as the shared master. Check the back view for stray eyes and the side for duplicated hands.

## C | Animate an existing sprite
Choose reference animation with one approved native direction. Supply the exact facing. Use the nearest available frame count and edit timing manually. These are separate action prompts.
- Idle: “Breath lifts sleeves a single pixel then releases. Hat tip settles one beat later. Both feet stay planted. One seamless cycle.”
- Walk: “Walk east in place. Alternate heel contact and passing pose. Robe follows the stride. Preserve wand hand and hat volume.”
- Cast: “Snap wand east on frame one, sleeve follows, recoil then settle. Fixed feet. No projectile.”
- Dodge: “Lean east into a compact sidestep, hat trails, compress on landing. No duplicates or smoke.” Author displacement separately.

## D | Additional asset briefs
Use individual character generation for one actor per prompt. Append the camera and outline settings from A.
- Tank: “Squat silver closed helm knight, single green plume and cape, emerald kite shield, simple gold lion, broad stance.”
- Melee: “Bareheaded red-haired swordsman, long orange scarf, leather coat, broad bright steel sword, low lunging stance.”
- Archer: “Violet pointed hood, visible brown longbow and pale fletching, slim silhouette, crouched draw.”
- Skeleton: “Small ivory skeleton, oversized skull, empty eye sockets, rusty short blade, hunched running pose, dark joints.”
- Knight: “Blackened iron guard, wine cape, cross shield, heavy mace raised behind helmet.”
- Cultist: “Muted burgundy hooded cult archer, shadow face, pale arrow, drawn bow.”
- Warden: “Massive iron sentinel wearing cracked bronze abbey bell for a helmet, glowing central slit, chained clapper held overhead.” Separate flail if it clips.
- Tileset: “Orthogonal 16 px quiet plum flagstones, thin dark seams, occasional chipped corner, low contrast, no objects or lighting.” Test a 5 × 5 repeat and scatter variants.
- Prop: “Isolated small carved grey ward monolith, chipped top, one amber circular rune, three base stones, front readable from above.” Put glow on another layer.
- Effect: “Thin branching violet lightning link, white core, angular broken steps, transparent background, no caster.” In engine attach endpoints to wet targets, add a blue droplet separately.

## E | Patch and export
Use Aseprite layers for body, gear and optional effects. Import Ward.gpl as anchors, add intermediate shades as needed. Pencil 1 px, onion skin adjacent frames, align contact feet, remove floating flecks, check on white and slate. Hide guides and background. Keep layered source. From a revision folder containing source/idle_S.aseprite and export/ use

    aseprite -b source/idle_S.aseprite --sheet-type horizontal --format json-array --data export/idle_S.json --sheet export/idle_S.png

Verify supported flags locally. Use GUI export with horizontal layout, no trim, packing or padding if necessary. Verify tag timing and frame order. Without Aseprite use PixelLab editing and save the actual source format.

Official references
- https://www.pixellab.ai/mcp
- https://www.pixellab.ai/docs/options/character
- https://www.pixellab.ai/docs/tools/animate-with-text-pro
- https://www.aseprite.org/docs/cli/
