# How the abbey rooms are drawn

Python with numpy and Pillow, plus an open Unity of a clone with the Unity CLI (see `../game.sh`). Work in a folder beside the clone, never in it:
copy this folder there as `env`, `tr3.py` next to it, and make the folders `env/orig`, `env/props`, `env/out` and `v`.

1. `env/orig`: the props as they were before this round, and `v/gr_<room>.png`: the three `Ground.png` as they were before this round. Both are in the git history (before "Four Mages: moving water").
2. `kit.py` takes column, angel and broken pillar from our own reference sheet `Abbey_Kit.png`. Run it first: it writes over the other props.
3. `redraw.py`, `redraw5.py`, then `finish.py` (needs the props of the first two rounds as `env/props_r1` and `env/props_r2`): cut the redrawn props from `boards/new_b*.png`, hard edges, few colours, standing where the old one stood.
   Then `flames.py <clone> 9 17`: the moving flames on the new wicks and bowls (9 and 17 are the columns of the two wicks).
4. `ground.py env/out`: recolours floors and walls, lays carpets and inlays, places the big wall pieces (`boards/new_*.png`), wets the stone and fades the window light, and lets the wall layer behind the rooms step back (`behind.py`).
5. Copy `env/props/*.png` except `bones.png` to `Art/Floors/NorthWalk`, then `export.py <clone>`: grounds, water maps, wheel.
6. In Unity: `Open.Go`, `PlaceWater.Go`, `PlaceLight.Go`. They replace their own objects and save the scene; nothing is built when the game starts.
7. `Look.All` in Play mode pictures 14 places. Always open the scene from disk first (`Open.Go`), Unity keeps the old one.

`pew_back.py <NorthWalk art folder>` draws the bench seen from behind, `pew_back.png`, from `pew.png`.

`sheets.py` and `pairs.py` make blind sheets, old against new with the sides shuffled. A new version stays only when it wins with two reviewers.
