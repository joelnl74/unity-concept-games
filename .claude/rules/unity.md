---
paths:
  - "Assets/**/*.{cs,uxml,uss,asmdef,asset}"
---

# Unity rules

## Configuration in ScriptableObjects

- One small asset per subject (`CoinRules`, `GolfCartConfig`), not one large settings asset. Class in `Config/` or beside its system, `sealed`, with `[CreateAssetMenu]`.
- Every value: `[SerializeField] private`, a read-only property, a `[Tooltip]` with the unit, and `[Min]` or `[Range]`.
- Read-only at runtime. State such as timers, coins and progress is in the model, never in the asset: in the Editor it would be saved, and two players would share it.
- A set of things (outfits, props, characters) is one Definition asset per thing, with a fixed text ID. Save the ID, never the asset name, the list position, an `EntityId` or an `Entity`.
- The asset copies its numbers into a plain struct (`ToSettings()`) for rules that also run in jobs or tests.
- `OnValidate` only corrects or checks its own values. Checks across assets belong in an Edit Mode test or a menu command.
- No secrets, tokens or invite codes in assets.

## Components

- A MonoBehaviour is an adapter: it receives Unity's messages, holds references and passes on. Rules and calculations go into plain C# classes that a test can create with `new`.
- References by `[SerializeField]`, or handed over by the component that puts the game together (`Init`, `Bind`). No `Find...`, tags, names, `SendMessage` or new singletons to wire things up.
- `GetComponent` once, in `Awake`, never per frame. `[RequireComponent]` when it must be there.
- `Awake` for itself, `OnEnable`/`OnDisable` to subscribe and unsubscribe, `Start` for others, `FixedUpdate` for physics, `LateUpdate` for the camera and what follows it.
- Unity objects: compare with `== null`. `?.`, `??`, `is null` and `is not null` do not see that an object was destroyed.
- A missing required reference is an error that names the object and the field. Do not repair it silently or hide it behind a null check.

## Statics and Play Mode

- Domain reload may be off, so static fields keep their value into the next Play Mode. Give each static field `[AutoStaticsCleanup]` or `[NoAutoStaticsCleanup]` (`Unity.Scripting.LifecycleManagement`). The first needs the type and the types around it to be `partial`, and does not go with a static constructor.

## Async

- `Awaitable` for frames, time and threads in the game; `Task` for services, and whenever more than one place waits for it. Never await the same `Awaitable` twice: it goes back into a pool.
- Every async method takes a `CancellationToken`. In a component that is `destroyCancellationToken`, read once in `Awake`; outside one, `Application.exitCancellationToken`.
- `async void` only for an event handler that cannot be anything else, with a `try` around all of it.
- After every `await` the object may be gone or the player may have left: check before you go on.

## Performance

- Nothing in `Update`, `FixedUpdate`, `LateUpdate` or a system may allocate each frame: no LINQ, no new lists, no strings, no lambdas that capture.
- Physics queries with a buffer (`OverlapSphereNonAlloc`), lists with a capacity, pools for things that come and go often.
- React to a change instead of asking every frame. Measure with the Profiler before making code harder to read for speed.

## Current systems only

- UI: UI Toolkit (UXML for structure, USS for looks). Input: Input System actions. No new uGUI, `OnGUI`, `UnityEngine.Input` or `Resources.Load`. Older parts that still use them stay until they are converted as a task of their own.
- Is a package not in `Packages/manifest.json`? Ask before adding it.
- No call that gives warning CS0618 (outdated). `FindAnyObjectByType` and `FindObjectsByType<T>()` only in tests and Editor tools.

## Assemblies, assets and tests

- Every game has its own assembly, `ConceptGames.<Game>`, with separate ones for `Editor` and `Tests`. Games never reference each other, except Rooftops, which uses Clean The Flue. What two games need goes in `ConceptGames.Shared`.
- Namespace: the one of the assembly. Folders per system (`Scripts/Shops`, `Scripts/People`), not per kind of class.
- An asset and its `.meta` move and are committed together. Never edit `.unity`, `.prefab` or `.asset` files as text.
- Edit Mode tests for rules, mappers and presenters; Play Mode tests for physics, scenes and input. Name: `Method_Situation_Result`. A fixed bug gets a test that failed before.
- After a change: compile, look for new messages in the Console, run the tests that cover it.
