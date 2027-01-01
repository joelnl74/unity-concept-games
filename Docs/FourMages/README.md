# Four Mages

The first playable test of the 2D co-op magic roguelike. You are one of four mages; the other three are played by the computer. The build has two questions to answer.

1. **Is it fun to finish a friend's spell?**
2. **Does gothic pixel art fit?** See [how the art is made](ART_WORKFLOW.md) and [art sources](ART_SOURCES.md).

## The idea

1. **Type.** Press one, two or three elements. There are 22 spells.
2. **Mark.** An element leaves a mark on every enemy it hits, for five seconds. The ring has the colour of the mage who made it, the shape shows the element.
3. **Finish.** Hit a mark with a different element and the two together set off the spell of that pair. When the mark is a friend's, the spell is twice as strong and wider, and the screen shows who set it up and who finished it.

| Pair | Spell | What it does |
|---|---|---|
| Fire + Water | Steam | A cloud that hides mages |
| Fire + Storm | Blast | A big explosion |
| Fire + Earth | Magma | Burning ground |
| Water + Storm | Chain lightning | Jumps from enemy to enemy |
| Water + Earth | Mud | Slows everything in it |
| Storm + Earth | Lodestone | Pulls enemies together |

Three different elements give a big spell. It takes longer to type and lands a little later, so aim ahead:

| Three | Spell | What it does |
|---|---|---|
| Fire + Storm + Earth | Meteor | Falls from the sky, the strongest hit |
| Water + Storm + Earth | Maelstrom | Pulls a whole group together |
| Fire + Water + Earth | Geyser | Throws up boiling water that stays hot |
| Fire + Water + Storm | Thunderstorm | A cloud that keeps striking |

The same element three times is the largest version of that element.

The practice yard has dummies and no danger. Press Enter for five waves, up to 110 enemies at once. Runners are fast and weak, brutes slow and strong. At most three attack one mage at a time, and each shows a red warning first. A fallen mage gets up when a friend stands beside them for three seconds. The fight is lost when all four are down.

## Controls

| Input | Gamepad | Action |
|---|---|---|
| WASD, mouse | Left and right stick | Move and aim |
| Q, E, R, F | A, B, X, Y | Fire, Water, Storm, Earth |
| Left click | Right trigger | Cast where you aim |
| Right click | Right bumper | Cast around you |
| Space | Left trigger | Dodge |
| Middle click | Left bumper | Point out an enemy, so the others aim at it |
| Enter | Start | Start the swarm, or play again |
| Esc | | Pause |
| F3 | | Debug panel: start the swarm, hurt or heal your mage, counts of every combo |

## The AI mages

They use the same commands as a player, at human typing speed and with imperfect aim. Each has a favourite element (Fire, Water, Earth), so Storm is free for you.

- They look at where you aim and put marks there for you to finish. An enemy you point out always comes first.
- They leave a mark to you until it is almost gone and only then finish it themselves.
- They stand around you with room between them, and step away from walls and warnings.
- They rest between spells, so they cannot beat the swarm without you.

## Tuning

Every number and text is in `Assets/Games/FourMages/Config`:

| Asset | What is in it |
|---|---|
| `SpellBook` | Name, damage, size and timing of each spell |
| `ComboConfig` | How long a mark lasts, how much stronger a shared combo is |
| `SwarmConfig` | The waves, doors and dummies |
| `EnemyConfig`, `MageConfig` | Health, speed, damage, dodge, getting up |
| `AiMageConfig` | Typing speed, aim, how long they leave a mark to you |
| `EffectsConfig` | How many particles, how much light and how much camera shake each event gives. `Shake Per Metre` 0 turns shaking off |
| `LightingConfig` | How far the moon dims for a big spell, the shadows that spells throw, the light of the gates, how the mages appear. `Darkness` and `Shadow Strength` 0 turn those off |
| `FourMagesMood` | Glow, contrast and dark edges of the picture |
| `LookConfig`, `HudTexts` | Pictures, colours and everything the player reads |

## Code

`Scripts/Battle`, `Scripts/Magic` and `Scripts/Party` are the rules in plain C#: no scene, no time of their own, one `MageCommand` per mage per step. That is what makes it possible to test whole fights, and it is the shape online play needs later. `Scripts/World` draws the fight, `Scripts/Effects` adds particles, light and shake and never carries information of its own, `Scripts/Lighting` lets the whole courtyard answer to big spells and shows at which gate the next wave comes in, `Scripts/Hud` is the on-screen info (presenter with a passive view).

The colour of a mage follows from the slot its peer ID gets (`PlayerSlots`), so every player sees the same colours.

## Not in this build

Online play, friendly fire, shields, knight and archer, tank and melee roles, weapons, the boss, upgrades, sound and final art.
