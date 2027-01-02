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

# Small and middle spells, drawn anew

Made by `pipeline/elements.py <out> [folder with the old ImpactWater pictures]`. Same names, sizes and order of frames as before, so the game only swaps the pictures.

| File | What changed |
|---|---|
| `ImpactFire1` to `3`, `ImpactBlast` | flames in six flat tones: flash, closed blaze, a ring that opens around the figures, single tongues, scorch |
| `ImpactStorm1` to `3` | a kinked bolt from above, a star where it lands, arcs that run over the floor, a violet scorch |
| `ImpactThunder` | a small cloud above that the bolt leaves, a storm bank of puffs on the floor |
| `ImpactLodestone` | stones are dragged in on violet threads, crash in frame 5, fall apart |
| `ImpactGeyser` | one tall and four small jets, heads that open and fall back, loose steam, rings at each foot |
| `ImpactWater1` to `3` | the crown is the old one, the pillar in its middle that looked like a chess pawn is a thin jet now |
| `ZoneBoil1` to `3` | domes that swell and burst in turn, heaps of small bubbles, thin steam, a light rim |
| `ZoneMud1` to `3` | wet mud: a film of water with cool light on it, slow bubbles, splashes around the rim |
| `ImpactThunderstormBig` (`party.py`) | bolts thin out at their end instead of plus signs, a jagged star in the middle |

# Spells in the language of the reference art (2 January 2027)

Made by `python pipeline/spells.py <out> [beginning of a name ...]`. The colours are sampled from `references/Elemental_Combos.png`. Same names, sizes, pivots and order of frames as before. Where a picture is named here and further up as well, this script is the one that counts.

| File | What it shows |
|---|---|
| `ImpactSteam`, `SteamBig`, `ZoneSteam1` to `3`, `ZoneWhiteFog1`, `2` | solid cream and grey curls with an open hook, drops and sparks |
| `ZoneMud1` to `3`, `ImpactMud`, `ZoneMudslide` | a puddle with arms, teal whirls, domes |
| `ZoneMagma1` to `3`, `ImpactMagma` | one branching crack with tall mauve rocks |
| `ImpactStorm1` to `3`, `ImpactThunder`, `ThunderstormBig`, `ZoneStorm1` to `3`, `ZoneStormFog1` to `3` | branching violet bolts with a white core, violet curls |
| `ImpactFire1` to `3`, `ImpactBlast`, `ImpactBakedClay` (new), `ZoneFireWhirl1`, `2` | a fan of spikes, single flames, smoke in curls, stones |
| `ImpactEarth1` to `3` with `b` and `c`, `ImpactVolcano`, `ImpactBuriedEmber`, `ImpactLodestone`, `EarthquakeBig`, `ImpactFaultline1`, `2`, `FallStone`, `FallLava` | large slabs, violet bands, cracks |
| `ImpactWater1` to `3`, `ImpactMaelstrom`, `ImpactGeyser`, `GeyserBig`, boiling pool | crowns, columns and rings of water with pale edges and outlined drops |
| `FirestormBig`, `MeteorBig`, `ImpactMeteor`, `ZoneSinkhole`, `ZoneBuriedEmber`, `ImpactRailstone`, `TargetLava` | the drawing is the old one, only the colours are new. Running it twice changes nothing |

In the game, steam, mud, magma and storm cloud are shown at 92 to 96 %, so that they keep their own colours (`LookConfig`, `zones`). See-through clouds let the floor show and lose their tones. The volcano stays for 1.1 seconds (`SecretLooks`, `landingSeconds`), because its bombs rain for that long.

# Frames and pivots

The pivot is the point that the game puts on the floor, measured from below as a part of the height. "Drawn for" is where the picture has its middle; where the game differs, the picture lands beside its target.

| Sheet | Frames | Size of one | Drawn for | In the game on 2 January 2027 |
|---|---|---|---|---|
| `ImpactFire`, `Storm`, `Water` 1, 2, 3 | 8 | 48 x 48, 80 x 72, 128 x 112 | 0.3 | 0.3 |
| `ImpactBlast`, `Thunder`, `Lodestone` | 8 | 128 x 112 | 0.3 | 0.3 |
| `ImpactGeyser` | 8 | 128 x 144 | 0.3 | 0.3 |
| `ImpactMagma`, `ImpactMud` | 8 | 80 x 72 | 0.3 | 0.3 |
| `ImpactEarth1` to `3`, each also `b` and `c` | 8 | 48 x 48, 80 x 72, 128 x 112 | **0.4** | 0.3, and 0.5 for `b` and `c` |
| `ImpactSteam` | 8 | 80 x 72 | **0.5** | 0.3 |
| `ImpactMeteor` | 8 | 136 x 96 | **0.5** | 0.3 |
| all `Impact...Big` | 8 | 240 x 168 | 0.5 | 0.5 |
| all `Zone...` 1, 2, 3 | 4, loop | 96, 144, 192 square | 0.5 | 0.5 |
| `Flight...` | 4, loop | 24 wide | 0.5 | 0.5 |
| `MeteorTarget` | 4, loop | 96 x 64 | 0.5 | 0.5 |
| `MeteorFall` | 6, loop | 40 wide | 0.15 | 0.15 |
| `BoneDrop` | 4 | 24 x 48 | 0 | 0 |
| `WarriorCut` | 4 x 5 | 112 square | 0.125 | 0.125 |
