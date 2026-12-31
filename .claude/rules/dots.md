---
paths:
  - "**/Ecs/**/*.cs"
---

# ECS, Jobs and Burst

Checked against Entities 6.7. All ECS code is in a folder `Ecs` inside its system, so that these rules load.

## When

- GameObjects are the default. ECS is for many things of the same kind, or for a part the Profiler shows to be slow. Not for one player, one cart or a menu.
- Keep one owner per thing: a position is written by a system or by a component, never by both.
- `com.unity.entities` missing from `Packages/manifest.json`? Ask before adding it. An `.asmdef` that uses it names at least `Unity.Entities`, `Unity.Collections`, `Unity.Mathematics`, `Unity.Burst` and `Unity.Transforms`; bakers also need `Unity.Entities.Hybrid`. A missing one gives an error in generated code that points somewhere else.

## Data

- Components are small unmanaged structs with public fields and no logic. Rules are in static methods (`XRules`) that the class version uses too.
- Numbers come from the ScriptableObject once: a baker, or the code that registers objects when a scene loads, copies `config.ToSettings()` into a component. Large tables that never change go into a blob asset. A job never sees the asset.
- A baker has no state, and calls `DependsOn(asset)` before it reads one, also when the asset is missing.
- On/off and commands: `IEnableableComponent`. Lists: `DynamicBuffer`. Adding and removing components every frame is slow.
- An `Entity` is valid only in this world and this session. Save and send a stable ID.

## Systems

- `partial struct ... : ISystem` with `[BurstCompile]`. `SystemBase` only when it must hold managed objects.
- `SystemAPI.Query` with `RefRO` and `RefRW` on the main thread; `IJobEntity` when there is enough work. Ask for read-only wherever you do not write.
- `Entities.ForEach`, `Job.WithCode` and `IAspect` no longer exist (removed in 6.5), though most examples online still use them.
- Structural changes go through an `EntityCommandBuffer` from an existing ECB system, with `.AsParallelWriter()` and a sort key in parallel jobs.
- Say where a system runs: `[UpdateInGroup]`, and `[UpdateBefore]` or `[UpdateAfter]` only when the order matters.
- Pass `state.Dependency` on. `Complete()` only where the result is needed at that moment.
- Native containers: the right allocator, disposed by their owner after the last job, also when loading fails.

## Between ECS and the rest

- Exactly one bridge class per model touches the `EntityManager` for the UI. It implements the model's interface, reads once per frame in `LateUpdate`, and raises `Changed` only when something changed.
- From UI to ECS: the bridge switches on a request component, and a system handles it on its next update. The UI never writes the state itself.
- Systems do not know UI, `GameObject` or `UnityEngine.Object`. Sound and effects follow from state or an event component that the bridge reads.

## Proof

- Test the rules without a world, and the system in a test world, with the same outcome as the class version.
- Claim that Jobs or Burst are faster only with a measurement of the same scene in a player build.
