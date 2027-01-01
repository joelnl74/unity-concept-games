# Ward Catacombs v2, art for the game

Source: the package `Ward_Catacombs_v2` supplied by the project owner on 2027-01-01. It stays outside the repository (127 MB); only what the game needs is here.

- `floors/north_walk/`: first floor. `Ground.png` floor, walls and everything flat; `Light.png` warm and blue light, drawn over the ground and under the figures; `props/` upright things, sorted by `foot`; `floor.json` rooms, openings, stairs, enemy groups, walkable cells, lights. `Preview.png` is for people only.
- `pipeline/floor.py` builds a floor from a layout file, `floorcheck.py` checks it.

Changed from the package's North Walk: wider rooms and passages (at least 5 m), enemies come out of doors and dark passages instead of standing on the route, two groups per fight room at least 10 m from where the party enters, room for four at every entry, no red on props, calmer floor, walls with cornice and plinth, rock around the floor for the camera edge.
