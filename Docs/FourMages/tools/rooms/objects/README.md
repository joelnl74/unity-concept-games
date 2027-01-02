# Where objects stand: look, plan and check without Unity

Python with numpy and Pillow. Work in an empty folder outside the clone.

1. `python <here>/scene.py > tree.txt`: every object of `NorthWalk.unity` with its place.
2. `python <here>/pairs.py`: every room before and after, from the scene and from `plan.py`. Light and water are only close to the game, so judge places with it, never light or colour.
3. `python <here>/check.py`: is every new place free, can players and enemies still reach everything, and how many objects stand alone.
4. `python <here>/doc.py`: the tables of `ROOM_OBJECTS.md`.

`plan.py` holds the verdict and the new place of every object. The numbers are those in the names in the scene (`brazier 24`), and start again on every floor.
