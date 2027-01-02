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
| `ImpactEarth1` to `3.png` | 48, 80 x 72, 128 x 112 | replaces the old ones: a low ring of spikes around an open middle, frames 5 and 6 break into pieces |

Made by `pipeline/burst.py`, `pipeline/party.py`, `pipeline/spikes.py`, and `pipeline/crumble.py` for the breaking frames.

`ImpactEarth1b`, `1c`, `2b` and so on are variants of the same size: pick one at random for every cast. The stone is dark by itself, so it needs no tint.

| File | Size | Use |
|---|---|---|
| `BoneDrop.png` | 4 pictures of 16 x 32 in a row | bones that fall from the vault, each with the streak of its fall; the bone fills the lower 11 pixels |
| `Particles.png` | as before | only the rows for dust (5) and steam (6) are new: see-through curls instead of grey dots |

Both come from `pipeline/debris.py`.
