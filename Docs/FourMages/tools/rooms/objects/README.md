# Where objects stand: look, plan and check without Unity

Python with numpy and Pillow. Work in an empty folder outside the clone.

1. `python <here>/scene.py > tree.txt`: every object of `NorthWalk.unity` with its place.
2. `python <here>/pairs.py`: every room before and after, from the scene and from `plan.py`. Light and water are only close to the game, so judge places with it, never light or colour.
3. `python <here>/check.py`: is every new place free, can players and enemies still reach everything, and how many objects stand alone.
4. `python <here>/doc.py`: the tables of `ROOM_OBJECTS.md`, from a `tree.txt` of the scene before the plan.

`plan.py` holds the verdict and the new place of every object. The numbers are those in the names in the scene (`brazier 24`), and start again on every floor.

## Put the plan for one floor into the game

Start from a clean floor; `apply.py` runs only once per room. `apply.py DrownedWorks tree.txt 3e` does one room only.

1. `python <here>/scene.py > tree.txt`, then `python <here>/apply.py NorthWalk tree.txt`. It changes the floor map in `Config` and `Ground.png` (`glow.py` moves the painted warm spots and leaves the holes of a room with depth open), and writes `moves.txt` beside the clone.
2. In Unity, with `tools/game.sh run`: `rooms/Open.cs Open.Go`, `rooms/objects/MoveObjects.cs MoveObjects.Go`, `rooms/PlaceLight.cs PlaceLight.Go`. They save the scene. A fire takes its lights along. On The Drowned Works run `rooms/depth/PlaceDepth.cs PlaceDepth.Go` after them, if that script is there: it finds the tomb and the candles of the Bell court by name and gives them their shadows again.
3. In Play mode `RoomPictures.Go` takes one picture per room, always from the same places. `rooms.txt` beside the clone says the file name and the floor: `after_ 0`.
4. Two versions of `Ground.png` in a merge: `join_ground.py` joins them, as long as they did not change the same pixels.
5. Add the floor or the room to `DONE` in `plan.py`. The tools then leave it as it is in the scene.
