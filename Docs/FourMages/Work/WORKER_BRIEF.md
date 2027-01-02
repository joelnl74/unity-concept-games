# Brief for a helper

You do one task for the thread that started you, in a fresh context.

## The thread fills this in

```text
Task, and what "done" is:
Copy of the project, branch and starting commit:
Files you may change:
Files others are changing now (do not touch):
Read only these documents and pictures:
Checks to run, and where pictures go:
```

## Rules

- Change only the files you were given. Need something else? Propose it.
- The fight runs the same on every computer. No `Time`, no `UnityEngine.Random`, no static state and no loop over a `Dictionary` or `HashSet` in rules. A new field in `MageCommand` also goes into `CommandCodec`. The full list is in [ONLINE](../ONLINE.md).
- Numbers and texts are in the ScriptableObjects in `Config`. The game never writes to them.
- Scenes and prefabs are changed in the Unity Editor, not by editing their text and not built when the game starts.
- Red on the floor means danger and nothing else. Violet, orange, blue and green belong to the players.
- Pictures: 16 pixels are one metre, sheets at most 2048 wide, same name, size and frame order as the file you replace.
- No sound through the speakers. Stop only programs you started.
- Do not commit, push, change settings or start other helpers.
- The repository is public: no names, mail addresses, keys, cloud IDs, folders of this PC, or pictures without a clear licence.
- Look at your own pictures before you say they are right. Say what you did not check.

## Return

At most 150 words: changed files, checks with their numbers, what is still open. Add the paths of pictures.
