# Hidden spells of the mages

**For developers. Players are not told: the game shows nothing of this before they find it.** Films of every spell come from `tools/HiddenSpells.cs`.

Twelve secret spells are typed, six come from the floor. Together with the 22 plain ones a mage has 40 spells, and the screen names none of them before you have made it once: a key shows `?`, and a secret spell looks like the strong version of its two elements. The first time, the game shows the name and how many you have found. **Menu, Your spells** lists what you found and how you typed it, with an empty place for every spell that is still missing. The empty places come last and say nothing about what belongs there. That is saved on this computer and only changes the screen: in the fight everybody can cast everything from the start, so it is the same for everybody online.

## Buttons

| | Fire | Water | Storm | Earth | Cast ahead | Cast around you |
|---|---|---|---|---|---|---|
| Keyboard | Q | E | R | F | left click | right click |
| Controller (Xbox names) | A | B | X | Y | right trigger | right bumper |
| D-pad | down | right | left | up | | |

## Typed: one element around another

Type the outer element, the inner one, the outer one again, then cast. Any other order of the same elements is the strong spell that everybody knows: Q E Q is Pressure cooker, Q Q E and E Q Q stay Strong Steam.

| Spell | Keyboard | Controller | Ahead | Around you | Rest |
|---|---|---|---|---|---|
| Pressure cooker | Q E Q | A B A | Three blasts, each wider. Leaves steam | The same around you | 8 s |
| Fire whirl | Q R Q | A X A | Walks on and pulls enemies into the fire | Three smaller ones | 9 s |
| Volcano | Q F Q | A Y A | Nine lava bombs rain around it. Leaves magma | The same around you | 10 s |
| White fog | E Q E | B A B | A mist of 11 metres that hides you for 10 s | The same around you | 10 s |
| Echoing lightning | E R E | B X B | Chain lightning that comes back twice, wider | The same around you | 8 s |
| Mudslide | E F E | B Y B | Carries enemies along. Leaves mud | Four smaller ones | 8 s |
| Ball lightning | R Q R | X A X | Drifts, strikes six times a second, bursts at the end | Two smaller ones | 11 s |
| Storm mantle | R E R | X B X | Lightning goes with you and strikes who comes close, 6 s | The same | 14 s |
| Railstone | R F R | X Y X | A straight line through everybody, 16 metres | Six lines | 6 s |
| Buried ember | F Q F | Y A Y | A trap for 25 s. Goes off when somebody steps on it | At your feet | 5 s |
| Sinkhole | F E F | Y B Y | Pulls everybody in, then closes | The same around you | 11 s |
| Faultline | F R F | Y X Y | Rock breaks out along a line, larger and larger | Four lines | 7 s |

While a hidden spell rests, the same keys make the strong spell of its two elements.

## From the floor: a strong element on what lies there

Put something on the floor, then cast one element **twice** (or three times) so that it lands inside it. Once is too weak.

| Spell | First | Then, onto it | Keyboard, complete | Controller, complete |
|---|---|---|---|---|
| Living storm | any steam | Storm, Storm | Q E click, R R click | A B RT, X X RT |
| Firedamp | any steam | Fire, Fire | Q E click, Q Q click | A B RT, A A RT |
| Glass burst | magma | Water, Water | Q F click, E E click | A Y RT, B B RT |
| Baked clay | mud | Fire, Fire | E F click, Q Q click | B Y RT, A A RT |
| Shattered floor | baked clay | Earth, Earth | E F click, Q Q click, F F click | B Y RT, A A RT, Y Y RT |
| Hail of stones | a thundercloud (Q E R) | Earth, Earth | Q E R click, F F click | A B X RT, Y Y RT |

The size follows what lay there, so White fog (E Q E), then R R, is the largest storm in the game. It works on what a friend put there too, and is then 1.5 times as strong. AI mages do it only after a person has shown it in the same run, or they would give it away; they never type a hidden spell.

## Blink

The dodge of a mage (Space; left trigger or a press on the left stick) looks like a blink: the mage comes apart, leaves faint shapes in its colour and comes together again. It is the same dodge as before in the fight. A warrior still rolls.

## Change something

- **Numbers and names**: `Config/Spells/<Spell>.asset`. `Repeat` is for more hits, `Roam` for what moves over the floor, `Rest Seconds` for the wait.
- **Strength of all of them together**: `Secret Power` and `Secret Friend Power` in `Config/ComboConfig.asset`. A plain mixed spell typed alone does 42%, a secret one 100%.
- **Pictures, light and particles**: `Config/SecretLooks.asset`, in the order of `SpellKind` and `ZoneKind`. The pictures come from `Art/WardStyleA/v2/pipeline/hidden.py`.
- **The whole list as data**: `SpellGuide.All`, every spell with the presses that make it. For a test room and for tools.
- **How strong each one is**: `tools/SpellPower.cs` casts all of them into the same group and counts.
- **Recipes**: `Scripts/Magic/HiddenRecipes.cs`. New kinds go at the end of `SpellKind` and `ZoneKind`.
- **How they are cast**: `Scripts/Battle/HiddenCasts.cs`; what they do on the floor: `SpellField`.
- **When the AI joins in**: `Reaction Crowd` and `Reaction Seconds` in `Config/AiMageConfig.asset`.
- **Start again as a new player**: delete the key `FourMages.SpellsMade` in PlayerPrefs.
