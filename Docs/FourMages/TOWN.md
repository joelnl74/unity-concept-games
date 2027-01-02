# The town between runs

**A proposal of 2 January 2027. Build nothing before the owner and the second tester have both said yes.**

The town is one square inside the abbey walls: the courtyard picture we already have. You walk around in it with your party, choose talents, practise, meet the paladin, and leave together through the gate. The first version is that one room with one person, and it needs no new picture.

![Map of the town: the party arrives in the middle, the gate is 12 metres north, the lectern and the paladin stand on both sides of the way](status/town-map.svg)

## What is decided

- The town opens for good when level 1 is won. Nobody has to repeat level 1.
- It starts small: talents, a test room and one new inhabitant.
- A specialisation comes from somebody in the town: a condition, a short task, then one slot changes. The paladin is first. A talent improves a slot, a specialisation replaces one.
- Won levels and unlocks are saved on every player's own PC. In a shared session the host's state counts.
- It is built after the new fights and rewards.

Everything below is advice, unless it says "checked". Checked means: read in the code, not run.

## Why one square

The other idea was a house with a room for every person, as in Hades. You discover more there, but the party spreads out, the way to the next run gets longer, and the hall and the rooms have to be drawn first. On a square you always see each other, and the gate is a little over two seconds away. The square can still grow towards rooms: the chapel and the graveyard behind the side doors exist.

## A visit

1. After a win the end screen has a button to the town. "Play again" stays, so a visit is never a duty.
2. The party stands on the square. You talk to the paladin, choose talents at the lectern and try moves on the dummies.
3. You walk into the gate, and the next run begins.

- It is the town of the host. The lobby stays for name, class and party code; after that you wait in the town instead of in a list, if the host has one.
- Computer friends take the empty places and walk along.
- Spells work and hurt nobody. Talking and choosing is for one player; the others can walk on.
- The gate works like the stairs: it waits for every player, at most ten seconds after the first.
- You come back because your task moves on after every run, also a lost one, because you can change talents and shield for free, and because somebody new comes with every won level. One level and one person are enough for a handful of visits. The rest has to come from the fights and rewards.

## The paladin

| Question | Proposal |
|---|---|
| Moves in when | level 1 is won, with any class |
| Task | block 20 hits with the shield, as a warrior; the count goes on over several runs |
| Slot that changes | the shield (E, or B on a controller), nothing else |
| Left click | a wall of light that covers you and friends close behind you |
| Right click | a burst of light that covers friends around you for a moment and pushes enemies away |
| As the first of two buttons | the next hit carries light, and gives a little health to the friend whose mark it hits |
| You give up | sending on a friend's spell, arrows that fly back, being covered while you strike |
| Change back | free, in the town |

Healing stays small, so nobody needs a paladin. Computer friends keep the normal shield.

## The talents

Checked: at level 4 a player has three points for three talents, so nothing is left to choose. Proposal: six talents per class, carry three, change them for free at the lectern.

- **Mage, new:** wider double spells; dodge again sooner; friends who finish your marks hit harder.
- **Warrior, new:** wider spin; walk at full speed while you block; help friends up twice as fast.

Checked: a talent is stored as `class * 3 + path`. A fourth talent per class shifts every number after it. Keep the old numbers, put new ones at the end, and use a list per class instead of the sum.

## What SAVE has to do

Every player's save remembers the won levels, level and experience per class, talents, task progress, and the specialisations they have and use. Who lives in the town follows from the won levels.

| Situation | What happens |
|---|---|
| The host has not won level 1, a guest has | They play level 1. The guest loses nothing and keeps their own shield and talents |
| The host has won, a guest has not | The guest stands in the host's town and may already work on the task |
| A guest wins | It counts in the guest's own save. The owner still has to say yes to this |

- Checked: `ProgressSave` returns an empty save when the version differs, and an older playtest would then write over the newer save. So use a **new key**, read the old one once, and leave it alone. Start with a test that loads a save text of today.
- Checked: every PC gives its own player the reward, so a win as a guest needs no extra message.
- Checked: when the host leaves during a run, the guests get no experience. Save after every floor.
- Checked: `-fmProfile` does not separate the progress of two windows on one PC. It has to, before anybody can test the table above.

## Pictures

The first version needs none: the paladin borrows the warrior. Later: the paladin standing (after the new warrior is ready) and a face, a small talk sign, signs for the gate and the yard, an icon for the shield of light, the wall of light, the burst of light, and light on the shield.

## Building order

Every step can go into a test version by itself.

| Step | Done when | Files | Ask the combining thread first |
|---|---|---|---|
| 1. Save: a won level is remembered | A save of today keeps every level and talent | `ProgressSave`, `HeroProgress`, `FourMagesGame`, `OnlineFlags`, `ProgressTests` | No, but tell it |
| 2. Square: one person and the gate, alone | After a win you walk to the paladin, talk, and start a run through the gate | New: `Town.unity`, `Town.asset`, `TownTexts.asset`, `Scripts/Town`, `Town.uxml`. Changed: `FourMagesGame`, `PartyOnline`, `OnlineConfig`, `BattleHud` | Yes, `BattleHud` |
| 3. Together: the party in the host's town | Four players on two networks walk in, talk and leave; somebody can join late | `PartyRoom`, `PartyRun`, `PartyOnline`, perhaps `Lobby.unity` | Yes, and the online thread |
| 4. Lectern: change talents | A change counts in the next run, also for a guest | `ProgressView`, `ProgressPresenter`, `HeroProgress`, `Scripts/Town` | No |
| 5. Yard: dummies | A changed talent works on the dummies at once | `Battle`, `StepRecord`, `HostSteps`, `GuestSteps` | Yes |
| 6. Shield of the paladin, free to try | Both testers find it fun, and the normal shield is still worth taking | `WarriorField`, `WarriorStance`, `WarriorConfig`, `Mage`, `ThreatField`, `Battle`, `HeroProgress`, `PartyRoom`, `PartyTicket`, `WarriorTexts`, `WarriorLook`, `LookConfig` | Yes |
| 7. Task: earn the shield | The count survives closing the game, and who has the shield keeps it | `Scripts/Progress`, `Scripts/Town`, `FourMagesGame` | No |
| 8. Talents: carry three of six | Old choices are kept, every new talent has a test | `Talent`, `ProgressConfig`, `SpellField`, `Battle`, `WarriorField`, `Mage` | Yes |

Notes for the builder, checked in the code:

- The town can be a floor without fights: with no enemies the stair is open at once, and `StairGathering` already waits for the party. Nobody has tried this.
- Such a floor would also give experience and count as a win. Switch that off in the town.
- Dummies are only placed when there are no floors, so step 5 changes `Battle`.
- Talents are fixed when a hero is made. Until step 5 a change counts from the next run.
- The start message has to say "town" or "dungeon".

## Not checked

- Whether the town makes players want one more run. Only a test with players can tell.
- The 20 blocks, the strength of the light and the distances are first guesses.
- How the courtyard looks with the light of the dungeon and the new screen parts.
