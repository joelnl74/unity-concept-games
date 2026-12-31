---
paths:
  - "**/*.cs"
---

# C# style

Microsoft's C# conventions, with the exceptions Unity needs. `.editorconfig` holds the part a tool can check.

## C# 9 is the limit

Microsoft's current guide uses newer C#. These do **not** compile in Unity 6.7: file-scoped namespaces, `global using`, raw string literals (`"""`), collection expressions (`[1, 2]`), `required`, `record struct`, primary constructors on classes and structs. `init` and `record` need a helper type this project does not have, and Unity cannot serialize records: use a `readonly struct` or a `sealed class`.

Fine to use: target-typed `new()`, switch expressions, pattern matching (`is not null`, `and`, `or`) on plain C# objects, `using` declarations, static local functions.

## Names

| What | Style | Example |
|---|---|---|
| Type, method, property, event, enum value, namespace | PascalCase | `ShopScreen`, `ShowPage` |
| Constant and `static readonly`, also private | PascalCase, no `k_` or capitals | `RetrySeconds` |
| Interface | `I` + PascalCase | `IGripQuery` |
| Any other private field, also static and `[SerializeField]` | camelCase, no `_`, `m_` or `s_` | `restockAfter` |
| Parameter, local | camelCase | `deltaSeconds` |
| Type parameter | `T` or `T` + name | `TModel` |
| Async method | ends in `Async` | `JoinAsync` |
| Enum | singular; plural with `[Flags]` | `GripKind`, `HandMasks` |

- **Private fields have no underscore.** Microsoft writes `_field`; Unity allows both. The project has thousands without, many of them saved in scenes, so this one follows the project.
- Public fields of save data (`PlayerProfile.coins`) keep their lower-case names: they are the names in the save file.
- Acronyms: two letters in capitals (`IOStream`), longer ones as a word (`HudPart`, `XmlReader`). `Id` and `Ok` are words. `UI` stays `UI`, `Fx` stays `Fx`.
- Booleans read as a statement: `isOpen`, `hasShops`, `canRest`. Never a negative (`notReady`).
- Units go in the name, or in the tooltip of a serialized field: `delaySeconds`, `speedMetresPerSecond`.
- Methods start with a verb, and a method that also saves or creates says so.
- Events say what happened: `Changed`, `DoorOpened`; before it happens: `DoorOpening`. The handler is `OnDoorOpened`.
- No empty words: `data`, `info`, `helper`, `util`, `Manager`, `Process`. Name what it really does.

## Layout

- Four spaces. Every brace on its own line, and braces on every `if`, `else`, `for`, `foreach`, `while`.
- One statement and one declaration per line. One type per file, with the same name as the file; a small private nested type is fine.
- `using` lines at the top, outside a block-scoped `namespace`. `System` first, then alphabetical.
- Always write the access modifier, `private` too, and choose the narrowest that works. `sealed` unless the class is made to be inherited.
- Order in a type: constants, serialized fields, other fields, constructor, events, properties, Unity messages in the order Unity calls them, public methods, private methods.
- Return early instead of nesting. No `else` after a `return`.
- About 40 lines per method and 4 parameters is the point to stop and split.

## Language

- `var` only when the type is on the same line (`new`, a cast) or cannot be written (tuples, LINQ). Not in `foreach`, except when it takes apart a tuple.
- `string` and `int`, not `String` and `Int32`. `&&` and `||`, not `&` and `|`.
- `$"..."` for short texts, `StringBuilder` in a loop, `nameof` for names of members.
- `readonly` on every field that is set once, but never on a `[SerializeField]` field: Unity does not save those.
- `Action` and `Func` instead of your own delegate types. A lambda only on an event you never have to leave.
- `event`, not a public delegate field. Public state is a property with a private setter.
- Catch only the exception you can handle, as specific as possible. Never an empty `catch`.

## Comments

- `///` summary on every public type and on members whose name does not say it all: what it is for, in one or two plain sentences.
- `//` for the reason, a trap or a unit. Not for what the line already says.
- No commented-out code, no history ("new", "v2", "was 5 before"): that is what git is for.
