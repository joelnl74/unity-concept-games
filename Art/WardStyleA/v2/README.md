# Ward Catacombs v2, art for the game

Source: the package `Ward_Catacombs_v2` supplied by the project owner on 2027-01-01. It stays outside the repository (127 MB); only what the game needs is here.

- `floors/north_walk/`: first floor. `Ground.png` floor, walls and everything flat; `Light.png` warm and blue light, drawn over the ground and under the figures; `props/` upright things, sorted by `foot`; `floor.json` rooms, openings, stairs, enemy groups, walkable cells, lights. `Preview.png` is for people only.
- `pipeline/floor.py` builds a floor from a layout file, `floorcheck.py` checks it.

Changed from the package's North Walk: wider rooms and passages (at least 5 m), enemies come out of doors and dark passages instead of standing on the route, two groups per fight room at least 10 m from where the party enters, room for four at every entry, no red on props, calmer floor, walls with cornice and plinth, rock around the floor for the camera edge.
- `figures/`: boss, brute and archer in four directions, made from the package's side views. `<Name>.png` with `<Name>.json` (cell size, rows, columns with times in ms, 0 = hold; pivot at the feet), `<Name>Fall.png` six fall pictures facing right, mirror for left. `frames/` are the generated source pictures, `revisions/` earlier versions. `pipeline/figures.py` assembles them, `pipeline/figurecheck.py` checks them.

## Environment, second version (after the style review)
- `pipeline/stone.py` holds the one stone of the whole dungeon: eleven grey violet tones, wall fronts, corner stones. Every prop passes through `regrade()`, which turns tan, pink and speckled stone into these tones and leaves wood, metal, flame, glass and bone alone.
- `masonry/` holds the redrawn doors, stairs and columns; they replace the package's pictures of the same name.
- Walls are one closed mass: every edge has a coping that runs around all corners, every wall front ends in corner stones, the inside is nearly black. Doors stand in a raised portal.
- No wooden bridges or plank floors any more: stone bridges with an arch (`bridge`) and laid abbey tiles (`tiles`).
- North Walk: the chest stands in the gallery.
- `rooms/` holds the first four rooms and their ruined pillar with the same one metre slabs (`pipeline/oldrooms.py`); same names and sizes as before.

## Where the pictures come from
- Drawn by our own code: wall fronts, copings, portals, floor slabs, abbey tiles, carpets, passages, all landmarks, bridge, water edges, columns (whole and ruined), ivy on the walls, the floors of the first rooms.
- Package pictures reworked with PixelLab: doors (`iron_open`, `oak_shut`, `seal_shut`), stairs (`stair_skull`, `stair_light`, `stair_up`, `stair_down`), `chest_open`; likewise the boss, brute and archer.
- Package pictures with only their colours adjusted: all other props, windows, banners, the water texture.
- The maps are reworked from the package's maps.
- The package states neither a maker nor a licence. Everything in the last three points depends on that answer.

## What moves
- `animated/` holds strips (one row of frames) and `animated.json`: cell size, frames, ms per frame, `lit`. Drawn by `pipeline/alive.py`.
- Flames (`fire_*`) are drawn unlit over the prop of the same name; the props themselves have no flame any more. Foot point and middle of the strip are the same as those of the prop.
- In each `floor.json`: `strips` (the sheets used), `animated` (strip, layer, foot in metres for every copy) and `water` (rectangles of open water in metres; repeat the 4 x 4 m water strip inside them, on the grid of whole 4 m).
- `fire_small` is for the small flames of the first rooms, places in `final/rooms/FLAMES.md`. `window_beam.png` is the light below a window in grey steps.

## Floors and side gates
- `pipeline/floorlife.py` puts rose medallions, grave slabs, worn ways, broken slabs and moss into `Ground.png`. Medallions and graves are placed by `roses` and `graves` in each layout. All of it is flat: nothing blocks.
- `pipeline/gates.py` draws the side gates of the first four rooms: closed masonry and stairs into the dark. The openings keep their place and size.

## Light on the floor
- Every patch of cool light belongs to an opening you can see: `throw()` in `floor.py` draws the shape of a `window` on the floor in front of it, sill at the wall, pointed top farthest away, always slanted the same way because the moon stands still. The stairs to daylight (`stair_light`) throw a straight one.
- No moonlight from windows outside the picture any more (Joeru, 2027-01-02: it looked randomly placed). A passage or room that needs cool light gets a window in its wall. The rose window throws its own round shape. `floorcheck.py` counts a cool light without an opening as a fault.
- Fire lights dry slabs in rings (`catch()`), strongest on the edges that face it. No mirror streaks: the floor is not wet.
