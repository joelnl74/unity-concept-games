# Floor circle for a spell of the whole team

Made by `pipeline/circle.py`. All pictures are 112 x 112, white and grey, pivot in the middle, so they lie exactly on each other. Multiply by a colour, point filter, under the figures.

- `TeamRing`: the empty circle, pale grey at about 70 %
- `TeamQuarter1` to `4`: clockwise from the upper right, each in the colour of the player who has joined
- `TeamHeart`: the middle, lights up when all four are in

`TeamPreview.png` shows one to four players.

# Meteor

`MeteorTarget.png` (`pipeline/meteor.py`): 4 frames of 96 x 64, loops, same size as before. It brings its own fire colours: no tint. Let it grow from half size in whole steps or fade in while the stone falls.
