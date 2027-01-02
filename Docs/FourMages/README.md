# Four Mages

The first playable test of the 2D co-op magic roguelike. You are one of four heroes, a mage or a warrior; the other three are played by the computer. The build has two questions to answer.

1. **Is it fun to finish a friend's spell?**
2. **Does gothic pixel art fit?** See [how the art is made](ART_WORKFLOW.md) and [art sources](ART_SOURCES.md).

## The idea

1. **Type.** Press one, two or three elements. There are 22 plain spells, and 18 secret ones that players find by themselves. The game names a spell only after you have made it; **Menu, Your spells** lists what you found. Developers have [every press](HIDDEN_SPELLS.md).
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

## The level

The practice yard has dummies and no danger. Press Enter (Start on a controller) to start the level: three rooms, about four minutes.

1. **Courtyard.** Three waves of skeletons. Then two doors open and you choose.
2. **Graveyard** (left, archers) or **chapel** (right, bombers). Three waves, up to 110 enemies at once, and things on the floor to walk around.
3. **Hall of the Bone Warden.** The boss, and the skeletons it calls.

Walk into the light of an open door to go on. The others come along, everybody is healed, and who was down gets up.

| Enemy | What it does | What you do |
|---|---|---|
| Skeleton | Walks up and hits | Keep away, group them |
| Runner | Fast and weak | The same, sooner |
| Brute | Slow and strong | Step back when it lifts its arms |
| Archer (graveyard) | Aims along a red line, a few at a time | Step out of the line |
| Bomber (chapel) | Lights its fuse beside you and blows up, skeletons around it too | Walk away from it, or beat it between the others |
| The Bone Warden | Slams a wedge in front of it; drops bones on a circle under each mage; calls twelve skeletons, twice | Step out of the red |

At most three attack one mage at a time. Everything that will hurt shows red on the floor first. A fallen mage gets up when a friend stands beside them for three seconds. The fight is lost when all four are down.

It is the first level, so it is meant to be won by somebody who joins in: in 30 simulated levels every player who joined in won, in three to five and a half minutes; a player who does nothing loses.

## Controls

| Mouse and keyboard | Controller | Action |
|---|---|---|
| WASD | Left stick | Move |
| Mouse | Right stick, or let go of it | Aim |
| Q, E, R, F | A, B, X, Y, or the D-pad: down, right, left, up | Fire, Water, Storm, Earth |
| Left click | Right trigger | Cast where you aim |
| Right click | Right bumper | Cast around you |
| Space | Left trigger, or press the left stick | Dodge. A mage blinks, a warrior rolls |
| Middle click | Left bumper, or press the right stick | Point out an enemy, so the others aim at it |
| Enter | Start | Start the swarm, or play again |
| Esc | View, or Start during a fight | Menu. B goes back |
| F3 | | Debug panel: start the swarm, hurt or heal your mage, counts of every combo |

**Aiming with a controller.** Push the right stick and you aim at an enemy in that direction. Let go and the aim stays on a good target by itself: the enemy you picked, a friend's mark you can finish, or the nearest. So your right thumb is free for A, B, X and Y. To keep aiming by hand, type with the D-pad. The numbers are in `PadAimConfig`.

The names on screen follow what you hold: keys, Xbox buttons or PlayStation buttons. They change as soon as you press something on the other one.

**Steam Deck.** Add `FourMages.exe` to Steam as a non-Steam game and choose Proton under Compatibility. The game shows the button names of the Deck. Tip: give the four back buttons A, B, X and Y in the controller settings of Steam, then you can type with your fingers and keep both thumbs on the sticks. The whole level was played with a simulated controller at the size of its screen (1280 x 800) and everything stays on screen; it has not been on a real Steam Deck yet.

**Sound.** You hear your own typing, and a bomb that burns, a bow and the boss that lifts its ball before they land. Master volume, music and sound effects are in the settings of the menu. Turning screen shake off there also turns the vibration of the controller off.

## Team-up

Finishing each other's marks fills the meter under the party. When it is full, hold C (left shoulder button, or press the right stick) to open a circle on the floor. Whoever casts or strikes into it joins, and all those elements become one big spell. The others help by themselves when the computer plays them. Code: `Scripts/Battle/TeamUp.cs`, numbers in `ComboConfig`.

## Levels and talents

Every run gives experience, also when you lose: 100, 150 and 250 for the three floors, and half of that for the fights won on a floor you did not finish. Level 2 to 4 give 1.5% health, 1% damage and one talent each. You choose it on the screen after a run with the same buttons as an upgrade, for the class you played.

| Mage | Warrior |
|---|---|
| Elements: marks last 2 seconds longer | Weapon master: magic stays in the weapon 2 hits longer |
| Ward: earth around you leaves a ring that stops arrows | Paladin: blocking puts light in your weapon, which heals friends through their marks |
| Bond: marks you finish fill the team-up 50% more | Priest: the hammer hits softer and leaves a circle that heals |

Friends played by the computer get the lowest level of the players and no talents. Numbers and texts are in `ProgressConfig`, the code is in `Scripts/Progress`. It is saved on your own computer.

## The AI friends

They fill in the classes that the players did not bring: beside one mage, a warrior and two mages. How they choose, how a warrior plays and how to add a class is in [FRIENDS](FRIENDS.md). The mages:

They use the same commands as a player, at human typing speed and with imperfect aim. Each opens with an element of its own, which changes every wave, so there is always one left for you.

- They look at where you aim and put marks there for you to finish. An enemy you point out always comes first.
- They leave a mark to you until it is almost gone and only then finish it themselves.
- They stand around you with room between them, walk around gravestones and pillars, and step out of most red areas in time.
- They rest between spells, so they cannot beat the swarm without you.

## Tuning

Every number and text is in `Assets/Games/FourMages/Config`:

| Asset | What is in it |
|---|---|
| `SpellBook` | Name, damage, size and timing of each spell |
| `SecretLooks` | How the secret spells look |
| `ComboConfig` | How long a mark lasts, how much stronger a shared combo is, how strong secret spells are |
| `SwarmConfig` | The rooms: size, doors, obstacles, waves, which room is behind which exit; the dummies |
| `EnemyConfig` | Health, speed and damage of each enemy; `Bow` for the archer, `Bomb` for the bomber, `Boss` for the three attacks of the boss |
| `MageConfig` | Health, speed, dodge, getting up |
| `AiMageConfig` | Typing speed, aim, how long they leave a mark to you, and how a computer warrior plays |
| `PartyConfig` | Which classes a good party has, the most important first |
| `PadAimConfig` | How a controller picks what you aim at |
| `EffectsConfig` | How many particles, how much light and how much camera shake each event gives. `Shake Per Metre` 0 turns shaking off |
| `LightingConfig` | How far the moon dims for a big spell, the shadows that spells throw, the light of the gates, how the mages appear. `Darkness` and `Shadow Strength` 0 turn those off |
| `SoundConfig` | How loud every sound is, how often it may play, how soft your friends are beside you, the music of each room |
| `RumbleConfig` | How strong the controller shakes when you are hit, when you fall, when the boss slams and for a shared combo. 0 turns a part off |
| `FourMagesMood` | Glow, contrast and dark edges of the picture |
| `LookConfig`, `HudTexts` | Pictures, colours and everything the player reads |

## Code

`Scripts/Battle`, `Scripts/Magic` and `Scripts/Party` are the rules in plain C#: no scene, no time of their own, one `MageCommand` per mage per step. That is what makes it possible to test whole fights, and it is the shape online play needs later. `Scripts/World` draws the fight, `Scripts/Rooms` shows the room you are in and its exits, `Scripts/Effects` adds particles, light and shake and never carries information of its own, `Scripts/Lighting` lets the whole courtyard answer to big spells and shows at which gate the next wave comes in, `Scripts/Sound` picks a sound for everything that happens and plays the music of the room, `Scripts/Hud` is the on-screen info (presenter with a passive view).

The colour of a mage follows from the slot its peer ID gets (`PlayerSlots`), so every player sees the same colours.

## Not in this build

Online play, friendly fire, shields, knight and archer, tank and melee roles, weapons, more levels, upgrades and talents and final art.

## The dungeon

`NorthWalk.unity` has three connected floors: the North Walk, the Ossuary and the Drowned Works. Stairs lead from one to the next, upgrades go along, and the Bone Warden waits in the last hall. The order is the list `Floor Configs` on `FourMagesGame`. It stands beside the arena in `FourMages.unity`. Both use the same rules, spells and figures. The hub has a card for each.

- The maps are `Config/NorthWalk.asset`, `Ossuary.asset` and `DrownedWorks.asset`: a grid of half-metre cells (wall, everybody, enemies only, low thing), the named areas, the fights with their gates, the weight, the chest and the upgrades. The picture of the floor is separate, so a change in one needs the same change in the other.
- `Scripts/Floors`: `WalkGrid` keeps bodies out of walls and stops spells and sight, `PathField` is the way to one mage from everywhere, `FloorRun` begins a fight when a player walks in and sends a fixed number of enemies.
- Only players begin a fight, open the chest or take the stair. Friends played by the computer follow.
- `Scripts/Boons`: after the first fight the party chooses one of three upgrades with the first three element keys. The chest on the long way gives one more, and the fourth key swaps the three once.

Not built yet: random rooms, permanent unlocks, online play.
