# Floor circle for a spell of the whole team

Made by `pipeline/circle.py`. All pictures are 112 x 112, white and grey, pivot in the middle, so they lie exactly on each other. Multiply by a colour, point filter, under the figures.

- `TeamRing`: the empty circle, pale grey at about 70 %
- `TeamQuarter1` to `4`: clockwise from the upper right, each in the colour of the player who has joined
- `TeamHeart`: the middle, lights up when all four are in

`TeamPreview.png` shows one to four players.

# Meteor

`MeteorTarget.png` (`pipeline/meteor.py`): 4 frames of 96 x 64, loops, same size as before. It brings its own fire colours: no tint. Let it grow from half size in whole steps or fade in while the stone falls.

# Large spells

All strips have 8 frames and lie under the figures.

| File | Frame | Use |
|---|---|---|
| `ImpactSteam.png` | 80 x 72 | steam up to 6 m radius, replaces the old one |
| `ImpactSteamBig.png` | 240 x 168 | steam above 6 m: one picture, no copies around it |
| `ImpactMaelstromBig.png` | 240 x 168 | maelstrom above 6 m: one picture, no copies around it |
| `ImpactGeyserBig`, `ThunderstormBig`, `FirestormBig`, `TidalWaveBig`, `EarthquakeBig` (each with `Impact` in front) | 240 x 168 | party spells above 6 m: one picture each |
| `ImpactEarth1` to `3.png` | 48, 80 x 72, 128 x 112 | replaces the old ones: slabs of bedrock in loose groups around an open middle, frames 5 to 7 are rubble |

Made by `pipeline/burst.py`, `pipeline/party.py`, and `pipeline/spikes.py`.

`ImpactEarth1b`, `1c`, `2b` and so on are variants of the same size: pick one at random for every cast. The stone is dark by itself, so it needs no tint.

| File | Size | Use |
|---|---|---|
| `BoneDrop.png` | 4 pictures of 24 x 48 in a row | bones that fall from the vault, each with the streak of its fall; the bone fills the lower 17 pixels, draw it at its own size |
| `Particles.png` | as before | new are the rows for fire (0, sparks with a short tail), dust (5) and steam (6, see-through curls) |

Both come from `pipeline/debris.py`.

| File | Size | Use |
|---|---|---|
| `ImpactMeteorBig.png` | 8 frames of 240 x 168 | the blow of the meteor, flat on the floor under the figures, ends as a black crater |
| `ZoneSteam1` to `3.png` | 4 frames of 96, 144, 192 | replaces the old ones: torn streaks that circle over the floor, open in the middle |
| `ImpactMeteor.png` | 8 frames of 136 x 96 | the normal meteor, as wide as it hits; the Big one is for the whole party |
| `WarriorCut.png` | 4 x 5 cells of 112: down, left, right, up, all around | replaces `warrior/cut`: strokes with a bright edge and streaks, the last row as three blades; white and grey, tint it |
| `TeamRing.png` | 112 x 112 | replaces the old one: twelve stones of a broken ring, tint it |
| `ZoneStorm1` to `3.png` | 4 frames of 96, 144, 192 | replaces the old ones: a low storm bank with one or two short bolts at a time |
