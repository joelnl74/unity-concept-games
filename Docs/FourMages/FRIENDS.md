# Friends played by the computer

A party is always four. The computer plays every place without a person.

## Which class they take

They fill in what the players did not bring. `Config/PartyConfig` holds the list **Wanted**: what a good party has, the most important first. Now that is warrior, mage, mage, mage.

| Players | Friends |
|---|---|
| One mage | Warrior, mage, mage |
| One warrior | Three mages |
| Two mages | Warrior, mage |
| A mage and a warrior, or two warriors | Two mages |
| Three mages | Warrior |

- The code is `Scripts/Party/FriendClasses.cs`. Every player counts for the first entry of their class that is still open, and the friends take the rest from the top.
- Alone, it happens when the dungeon or the arena starts, and again when you change class before the first fight.
- Online, only the host does it. The lobby shows what the computer will play, and it changes while people choose. From the start of a run the heroes stay as they are.
- Somebody who leaves during a run is replaced by the computer with the same class. Somebody who comes in during a run takes over a hero of the class they chose, or another one when there is none.

## How they play

`AiFriend` is the same for everybody: walking, rolling away, helping a fallen friend. Then the mind of the class decides.

| Class | Mind | What it does |
|---|---|---|
| Mage | `AiMage` | Sets up marks where you aim, finishes yours, leaves fresh ones to you, charges a warrior now and then |
| Warrior | `AiWarrior` | Stands in front, goes for whoever threatens a friend, raises the shield when a friend is surrounded, hits marks with the magic in its weapon, does not take a fresh mark with the chain. Stays near the player, and only leaves for the last three enemies, so nobody has to look for the last archer |

The numbers are in `Config/AiMageConfig`; those of the warrior under "Playing a warrior".

## Add a class

1. Add it to `HeroClass`, with its numbers in `PartyConfig` in the same order.
2. Write a mind that implements `IFriendMind`. It gets a command that already holds where a careful friend would walk. Use only the random it is given, and no time of its own: see [ONLINE](ONLINE.md).
3. Give it its own field and its own case in `AiFriend`. One field per class, because a saved fight has to know the real type.
4. Put it in the list Wanted.

`FriendClassesTests` fails for a class without a mind.

## How strong the warrior is

It should be about as useful as a mage, and the player has to stay needed. Measured on 2 January 2027 with a pilot in the place of the player, who knows no hidden spells. Twelve whole dungeons per party:

| Player and friends | Won | Time | Falls per run |
|---|---|---|---|
| Mage, three mages (playtest 8) | 12 of 12 | 428 s | 4.7 |
| Mage, a warrior and two mages (playtest 10) | 12 of 12 | 331 s | 0.9 |
| Two mages, two mages (playtest 8) | 9 of 12 | 436 s | 5.1 |
| Two mages, a warrior and a mage (playtest 10) | 11 of 12, one ran out of time | 415 s | 4.0 |
| Warrior, three mages (playtest 10) | 10 of 12, one lost and one pilot stood still | 328 s | 1.3 |

The warrior of playtest 10 hits a quarter to a third harder than before. That changed little: without it the two parties with a warrior friend needed 317 and 446 s, with 1.8 and 3.0 falls. Measure again with `tools/PartyRuns.cs`.

- A mage who uses hidden spells all the time needs half the time, 156 s, and nobody falls.
- Beside a warrior, a single mage finishes about half as many spells as beside three mages: 6 in a run instead of 12. Ask real players whether they miss that.
- In the run that ran out of time, the last two archers stood behind water until the end. The warrior only goes around what is right in front of it.
- The pilot that stood still walked up and down between two places in the Glass gallery, around (31.5, 16). `PathField` sent it there, and enemies use that too. Not seen with a computer friend or an enemy.

The rest after a move (`Rest Seconds Min` and `Max`) changes this the most: on playtest 8, half of it took the time of the first party from 362 to 328 s.
