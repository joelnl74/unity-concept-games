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

It should be about as useful as a mage, and the player has to stay needed. Measured with a pilot in the place of the player, whole dungeons, 12 to 16 per party:

| Player and friends | Won | Time | Falls per run |
|---|---|---|---|
| Mage, three mages (before) | 12 of 12 | 428 s | 4.7 |
| Mage, a warrior and two mages | 16 of 16 | 362 s | 1.3 |
| Two mages, two mages (before) | 9 of 12 | 436 s | 5.1 |
| Two mages, a warrior and a mage | 14 of 16 | 432 s | 4.4 |

The rest after a move (`Rest Seconds Min` and `Max`) changes this the most: with half of it the first party needs 328 s.
