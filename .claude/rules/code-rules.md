# Code rules for every game in this project

Unity 6.7 (`6000.7.1f1`), C# 9, URP. The full explanation with a worked example is in `Docs/CODE_GUIDELINES.md`.

## Read before you write

The rules below load by themselves once a matching file is opened. When you create the first file of something, nothing has been opened yet, so read them yourself. Tell every helper you start to do the same.

| Before you write | Read |
|---|---|
| any C# | `.claude/rules/csharp-style.md` and `.claude/rules/unity.md` |
| a screen, HUD part, menu, or a new system with state | `.claude/rules/architecture.md` |
| anything with `Unity.Entities`, Jobs or Burst | `.claude/rules/dots.md` |

## Which rule wins

1. What the user asks for now.
2. The rules of a game or a style guide for that game.
3. These files.
4. Microsoft's C# conventions, then Unity's own guide, for whatever is not covered here.

## Always

- Numbers that somebody may want to tune, and texts that players read, are in a ScriptableObject, not in code.
- A ScriptableObject is configuration: never write to one while the game runs.
- Game rules do not know the screen. The screen does not decide game rules.
- One owner for every piece of state. Everybody else reads it or asks the owner to change it.
- Every subscription has an unsubscription, every native container and `IDisposable` an owner that disposes of it.
- Scenes and prefabs are laid out in the Unity Editor, never built from code when the game starts.

## Existing code

- These rules are for new code and for code you have to rewrite anyway. Do not restyle, rename or restructure other code along the way.
- In a small change to an older file, follow the style of that file.
- Never rename a serialized field without `[FormerlySerializedAs]`: scenes and prefabs silently lose the value.
- Older screens mix view and logic. Split one only when the task is about that screen, and say so first.
