# Four Mages

A 2D co-op roguelike in gothic pixel art. Four heroes go down into the catacombs, finish each other's spells and try to beat the Bone Warden at the bottom. Play alone or online with up to four people; the computer plays the empty places.

It is a prototype. The newest public version, for Windows, is the highest Four Mages playtest on the [releases page](https://github.com/joelnl74/unity-concept-games/releases). This page describes the code in this folder, which can be a little ahead of it.

![Two mages set off a meteor among the skeletons of the North Walk](status/north-walk.jpg)

*The first floor, in an earlier playtest.*

The main question of the prototype: **is it fun to finish a friend's spell?**

## Play

- **The public version:** download the zip from the release, unpack all of it and start `FourMages.exe`.
- **From the project:** open the repository in Unity (the version is in `ProjectSettings/ProjectVersion.txt`), press Play in the hub and choose "Four Mages: the dungeon". Or open the scene `Lobby.unity`.

In the lobby you choose mage or warrior, and then one of three ways in:

- **Make a party** gives you a code for your friends. You start the dungeon; they can also come in later.
- **Join** with the code of a friend.
- **Play alone** with three friends played by the computer.

No account is needed. Everybody needs the same build. Who leaves is replaced by the computer and can come back with the same code; when the host leaves, the party is over. A copy of this project needs its own Unity Cloud link before it can go online. How it works, and how to test it on one computer, is in [ONLINE](ONLINE.md).

## The dungeon

Three floors, each with connected rooms, a short and dangerous way, and a longer one.

| Floor | Rooms with a fight |
|---|---|
| The North Walk | Scribe's fork, Glass gallery, Bell hall |
| The Ossuary | Bone nave, Vigil of the angels, Flooded graves |
| The Drowned Works | Sluice hall, Pump gallery, Valve house, and the Bone Warden in the Bell court |

- **Fights.** A fight begins when a player walks into the room: 16 to 51 enemies come through its gates, and then it is over. Afterwards everybody gets 40% of their health back and the fallen get up.
- **Upgrades.** After the first fight of each floor, and at the chest on each floor, everybody chooses one of three upgrades for the rest of the run. It is yours alone, and everybody gets other cards. Friends played by the computer choose for themselves. When one player has chosen, the others have 15 seconds left, and so has somebody who drops out and comes back; alone you have all the time you want. Four of them change how you play: your dodge leaves fire, your steam heals, lightning jumps on from an enemy that falls with your storm mark, or your stones pull enemies together.
- **The first run.** A new mage begins with fire, and gets water, storm and earth after the first, second and third fight. From the second floor on all four are there, and so they are in every run once all fights of the first floor are won, in one run or spread over a few. Friends of the computer and warriors are not affected.
- **Other fights in every run.** The rooms stay, but each fight can go in three ways: a march from both gates, a hunt with many runners from the far gate, or an ambush with archers, bombers and a late brute. On one floor no way comes back before the others have been there. Online everybody gets the same fights.
- **The hanging weight.** Hit it with a spell and it falls on whoever stands below, also on you.
- **The stairs** open when the fight that guards them is won and nobody is left. They take the whole party to the next floor, healed. They wait for the other players who stand, ten seconds at most.
- Only players begin fights, open chests and take the stairs. Friends played by the computer follow.

| Enemy | What it does | What you do |
|---|---|---|
| Skeleton | Walks up and hits | Keep away, group them |
| Runner | Fast and weak | The same, sooner |
| Brute | Slow and strong | Step back when it lifts its arms |
| Archer | Aims along a red line, a few at a time | Step out of the line |
| Bomber | Lights its fuse beside you and blows up, skeletons around it too | Walk away from it, or beat it between the others |
| The Bone Warden | Slams a wedge in front of it; drops bones on circles on the floor; calls twelve skeletons, twice | Step out of the red |

Red on the floor always means an attack that is about to land. A fallen hero gets up when a friend stands beside them for three seconds. The run is lost when all four are down. It is the first level, so it is meant to be easy.

## Mages: finish each other's spells

1. **Type.** Press one, two or three elements, then cast. There are 22 plain spells, and 18 secret ones that players find by themselves. The game names a spell only after you have made it; **Menu, Your spells** lists what you found, with empty places for the rest. Developers have [every press](HIDDEN_SPELLS.md).
2. **Mark.** An element leaves a mark on every enemy it hits, for five seconds. The ring has the colour of the mage who made it, the shape shows the element.
3. **Finish.** Hit a mark with a different element and the two together set off the spell of that pair. When the mark is a friend's, the spell is more than twice as strong and wider, and the screen shows who set it up and who finished it. A mixed spell that you make all by yourself does less than half its damage.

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

## The warrior: borrow a friend's magic

The warrior uses the same four buttons for sword, shield, hammer and chain. Press one or two, then strike ahead or around you.

| Weapon | What it does | As the first of two |
|---|---|---|
| Sword | A wide sweep | Makes the second one wider |
| Shield | Blocks what comes from the front; around you it pushes enemies away | You stay covered during the strike |
| Hammer | A slow, heavy blow that throws enemies back | The second one pushes harder |
| Chain | Pulls enemies close | Pulls them in before the strike |

The same weapon twice is its heavy version.

- **Magic in the weapon.** A mage's spell that passes close to the warrior, or is cast around both, charges the weapon for a few hits. The chain can also take a friend's mark from an enemy. A charged hit is stronger and finishes the marks of friends, like a spell does.
- **Redirect.** A raised shield sends a friend's spell on to where the warrior aims, stronger than before. Storm splits into five.

## Team-up: one big spell together

Finishing each other's marks fills the meter under the party; twelve fill it. Hold the team-up button to open a circle on the floor. For four seconds, whoever casts or strikes into it joins, and up to three different elements become one big spell. Friends played by the computer join by themselves.

## Levels and talents

Every run through the dungeon gives experience, also when you lose: 100, 150 and 250 for the three floors, and up to half of that for the fights won on a floor you did not finish. Each class has its own level. Levels 2 to 4 each give 1.5% health, 1% damage and one talent, which you choose on the screen after a run.

| Mage | Warrior |
|---|---|
| Elements: marks last 2 seconds longer | Weapon master: magic stays in the weapon 2 hits longer |
| Ward: earth around you leaves a ring that stops arrows | Paladin: blocking puts light in your weapon, which heals friends through their marks |
| Bond: marks you finish fill the team-up 50% more | Priest: the hammer hits softer and leaves a circle that heals |

Friends played by the computer get the lowest level of the players and no talents. Progress is saved on your own computer.

## Friends played by the computer

They fill in the classes that the players did not bring: beside one mage, a warrior and two mages. How they choose, how a warrior plays and how to add a class is in [FRIENDS](FRIENDS.md).

They use the same commands as a player, at human typing speed and with imperfect aim. Each mage has a favourite element, shown beside the name, which changes with every fight. The mages:

- They look at where you aim and put marks there for you to finish. An enemy you point out always comes first.
- They leave a mark to you until it is almost gone and only then finish it themselves.
- They send a spell past a warrior now and then, to charge the weapon.
- They keep room between them, walk around walls and pillars, step out of most red areas in time, and help a fallen friend.
- They rest between spells, so the fight needs you.

## Controls

| Mouse and keyboard | Controller | Action |
|---|---|---|
| WASD | Left stick | Move |
| Mouse | Right stick, or let go of it | Aim |
| Q, E, R, F | A, B, X, Y, or the D-pad: down, right, left, up | Mage: fire, water, storm, earth. Warrior: sword, shield, hammer, chain |
| Left click | Right trigger | Cast or strike where you aim |
| Right click | Right bumper | Cast or strike around you |
| Space | Left trigger, or press the left stick | Dodge. For a mage it is a blink |
| Middle click or C | Left bumper, or press the right stick | Press: point out an enemy, so the others aim at it. Hold, when the meter is full: team-up |
| Q, E, R | A, B, X | Choose an upgrade or a talent. F or Y shows three other upgrades, once, at a chest |
| Tab | View | Mage or warrior, before the first fight when you play alone |
| Enter | Start | After a run: play again, or back to the lobby. In the arena: start the swarm |
| Esc | View, or Start during a fight | Menu. B goes back |
| F3 | | Debug panel: hurt or heal your hero, beat everybody, counts of every combo |

**Aiming with a controller.** Push the right stick and you aim at an enemy in that direction. Let go and the aim stays on a good target by itself: the enemy you picked, a friend's mark you can finish, or the nearest. So your right thumb is free for A, B, X and Y. To keep aiming by hand, type with the D-pad. The numbers are in `PadAimConfig`.

The names on screen follow what you hold: keys, Xbox buttons or PlayStation buttons. They change as soon as you press something on the other one.

**Steam Deck.** Add `FourMages.exe` to Steam as a non-Steam game and choose Proton under Compatibility. The game shows the button names of the Deck. Tip: give the four back buttons A, B, X and Y in the controller settings of Steam, then you can type with your fingers and keep both thumbs on the sticks. It was tested with a simulated controller at the size of its screen (1280 x 800), not yet on a real Steam Deck.

**Sound.** You hear your own typing, and a bomb that burns, a bow and the boss that lifts its ball before they land. Master volume, music and sound effects are in the settings of the menu. Turning screen shake off there also turns the vibration of the controller off.

## Tuning

Every number and text is in `Assets/Games/FourMages/Config`:

| Asset | What is in it |
|---|---|
| `SpellBook` | Name, damage, size and timing of each spell |
| `SecretLooks` | How the secret spells look |
| `NorthWalk`, `Ossuary`, `DrownedWorks` | One dungeon floor each: map, areas, fights, weight, chest, stair, upgrades |
| `ComboConfig` | How long a mark lasts, how much stronger a shared combo is, how strong secret spells are, the team-up |
| `WarriorConfig`, `WarriorBodyConfig` | Weapons, shield and borrowed magic; health and speed of the warrior |
| `ProgressConfig` | Experience, levels and talents |
| `PartyConfig` | Which numbers belong to which class, and which classes a good party has, the most important first |
| `SwarmConfig` | The rooms of the arena: size, doors, obstacles, waves, which room is behind which exit; the dummies. The dungeon scene has its own, `NorthWalkSwarm` |
| `EnemyConfig` | Health, speed and damage of each enemy; `Bow` for the archer, `Bomb` for the bomber, `Boss` for the three attacks of the boss |
| `MageConfig` | Health, speed, dodge, getting up |
| `AiMageConfig` | Typing speed, aim, how long they leave a mark to you, and how a computer warrior plays |
| `PadAimConfig` | How a controller picks what you aim at |
| `EffectsConfig` | How many particles, how much light and how much camera shake each event gives. `Shake Per Metre` 0 turns shaking off |
| `LightingConfig` | How far the moon dims for a big spell, the shadows that spells throw, the light of the gates, how the mages appear. `Darkness` and `Shadow Strength` 0 turn those off |
| `SoundConfig` | How loud every sound is, how often it may play, how soft your friends are beside you, the music of each room |
| `RumbleConfig` | How strong the controller shakes when you are hit, when you fall, when the boss slams and for a shared combo. 0 turns a part off |
| `FourMagesMood` | Glow, contrast and dark edges of the picture |
| `LookConfig`, `WarriorLook` | Pictures and colours |
| `HudTexts` (arena), `NorthWalkTexts` (dungeon), `WarriorTexts` | Everything the player reads in a fight |

The numbers and texts of the lobby are in `Assets/Games/FourMages/Online/Config`.

## The old arena

The first playable test is still there as "Four Mages: the arena" in the hub, scene `FourMages.unity`. It uses the same rules, spells and figures, is played alone, and gives no experience. After a practice yard with dummies you go through three rooms: the courtyard, then the graveyard (archers) or the chapel (bombers), then the hall of the Bone Warden. Enemies come in waves, up to 110 at once.

## Code

| Folder | What it does |
|---|---|
| `Scripts/Battle`, `Magic`, `Warrior`, `Party`, `Floors`, `Boons` | Mostly the rules in plain C#: no scene, no time of their own, one `MageCommand` per hero per step. So whole fights can be tested, and every computer online works out the same fight |
| `Scripts/Steps` | Steps of a fight, its save and load, and the checksum for online play |
| `Scripts/Progress` | Experience, levels, talents and the save |
| `Scripts/World`, `Rooms` | Draw the fight and the rooms, and read the controls. `FourMagesGame` puts the game together |
| `Scripts/Effects`, `Lighting`, `Sound` | Particles, light, shake and sound. They never carry information of their own |
| `Scripts/Hud` | The on-screen info: a presenter with a passive view |
| `Online` | Lobby, party, and the connection through Unity Relay |
| `Tests`, `Online/Tests` | Edit mode tests, including whole runs through the dungeon |

- **A floor** is a grid of half-metre cells (wall, everybody, enemies only, low thing) with its areas and fights. Its picture is separate, so a change in one needs the same change in the other. The order of the floors is the list `Floor Configs` on `FourMagesGame` in `NorthWalk.unity`.
- **In the floor rules,** `WalkGrid` keeps bodies out of walls and stops spells and sight, `PathField` finds the way to a hero from everywhere, and `FloorRun` begins the fights. `StairGathering` lets the stairs wait until every player who stands is there, at most `gatherSeconds` (10) after the first one. Who is down gets up on the next floor.
- **Colours** follow the place of a player in the party, so everybody sees the same ones.
- **Before you change the fight,** read the rules in [ONLINE](ONLINE.md). Breaking one makes computers drift apart.

## Not in the game yet

Random rooms, permanent unlocks, more floors, and more classes such as an archer or a tank.

Not tested yet: play between two homes, three or four people together, a real controller, and a slower PC.

## More to read

| Page | For |
|---|---|
| [Work/START_HERE](Work/START_HERE.md) | Working on this game: state, tasks, rules, tests and builds |
| [ONLINE](ONLINE.md) | Online play |
| [STYLE](STYLE.md), [ART_WORKFLOW](ART_WORKFLOW.md) | How the pixel art looks and how it is made |
| [ART_SOURCES](ART_SOURCES.md) | Where pictures and sounds come from |
