# Code guidelines

How code is written in this project, for people and for Claude. The rules themselves are short files that Claude loads by itself; this page explains them and shows one complete example.

| File | About | Loaded |
|---|---|---|
| [code-rules.md](../.claude/rules/code-rules.md) | What always applies, and which rule wins | always |
| [csharp-style.md](../.claude/rules/csharp-style.md) | Names, layout and language | with a `.cs` file |
| [unity.md](../.claude/rules/unity.md) | ScriptableObjects, components, async, performance, tests | with a file in `Assets` |
| [architecture.md](../.claude/rules/architecture.md) | Model, view, presenter, view model, mapper | with a `.cs` or `.uxml` file |
| [dots.md](../.claude/rules/dots.md) | Entities, Jobs, Burst and the bridge to the UI | with code in a folder `Ecs` |
| [.editorconfig](../.editorconfig) | The part Visual Studio, Rider and VS Code check | by the editor |

To change a rule, change it in the rule file; this page repeats as little as possible.

## Where we differ from Microsoft

The base is [Microsoft's C# conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions) and [their naming rules](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/identifier-names), with [Unity's guide](https://unity.com/how-to/naming-and-code-style-tips-c-scripting-unity) for what is special to Unity.

| Microsoft | Here | Why |
|---|---|---|
| Private fields `_name`, static `s_name` | `name` | The whole project does so, and names of serialized fields are saved in scenes and prefabs |
| File-scoped namespaces, raw strings, collection expressions, primary constructors | Not used | Unity 6.7 compiles C# 9 |
| `record` for data | `readonly struct` or `sealed class` | Needs an extra type, and Unity does not serialize records |
| `readonly` wherever possible | Not on `[SerializeField]` fields | Unity does not save readonly fields |
| `?.`, `??`, `is null` | Not on Unity objects | They do not see that an object was destroyed |

## The architecture in one picture

```mermaid
flowchart LR
    Config[Config<br/>ScriptableObject] -->|numbers| Model
    Rules[Rules<br/>static class] --- Model
    Model -->|Changed| Presenter
    Presenter -->|Rest| Model
    Presenter -->|asks| Mapper[ViewModelMapper]
    Mapper -->|ViewModel| Presenter
    Presenter -->|Render| View[View<br/>UXML, USS]
    View -->|RestRequested| Presenter
    Controller[ViewController<br/>MonoBehaviour] -.makes and clears.-> Presenter
    Controller -.makes and clears.-> View
    Ecs[ECS: components, system, bridge] -.can take the place of.-> Model
```

This is Model-View-Presenter with a passive view. Why this one:

- **It can be tested.** Model, mapper and presenter are plain C# classes: their tests need no scene and take milliseconds.
- **ECS fits in.** The presenter only knows an interface. Whether a class or a thousand entities are behind it makes no difference to the screen.
- **The look can change alone.** A new layout touches UXML, USS and the view, never a rule.
- **No garbage per frame.** The view model says when nothing visible has changed.

Not everything needs all parts. "How much of it" in [architecture.md](../.claude/rules/architecture.md) says when less is enough.

## Example: a stamina bar with a Rest button

An invented example, kept out of `Assets` so it does not end up in a game. It was compiled as C# 9 with the compiler and assemblies of Unity 6000.7.1f1 and Entities 6.7.0, and its two tests passed (2027-01-01). It was not run inside a scene.

The UXML needs an element `stamina` with a `ProgressBar` named `staminaBar` and a `Button` named `staminaRest`.

### Configuration and rules

**`StaminaConfig.cs`**

```csharp
using UnityEngine;

namespace ConceptGames.Example
{
    /// <summary>What designers tune. Read-only while the game runs.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Stamina Config", fileName = "StaminaConfig")]
    public sealed class StaminaConfig : ScriptableObject
    {
        [SerializeField, Min(1f), Tooltip("Stamina when fully rested, points.")]
        private float max = 100f;
        [SerializeField, Min(0f), Tooltip("What comes back while resting, points per second.")]
        private float recoveryPerSecond = 12f;
        [SerializeField, Range(0f, 1f), Tooltip("The bar warns below this share of the maximum.")]
        private float lowShare = 0.25f;

        public float LowShare => lowShare;

        /// <summary>A plain copy for the rules, so that jobs and Burst never see the asset.</summary>
        public StaminaSettings ToSettings() => new StaminaSettings { Max = max, RecoveryPerSecond = recoveryPerSecond };
    }
}
```

**`StaminaRules.cs`**

```csharp
using UnityEngine;

namespace ConceptGames.Example
{
    /// <summary>The numbers the rules need. Unmanaged, so it also fits in an ECS component.</summary>
    public struct StaminaSettings
    {
        public float Max;
        public float RecoveryPerSecond;
    }

    /// <summary>The rules themselves: no state, no scene, no allocation. The class and the ECS system both use them.</summary>
    public static class StaminaRules
    {
        public static bool CanRest(float current, in StaminaSettings settings) => current < settings.Max;

        public static float Recover(float current, in StaminaSettings settings, float deltaSeconds)
        {
            return Mathf.Min(settings.Max, current + settings.RecoveryPerSecond * deltaSeconds);
        }
    }
}
```

### Model

**`IStamina.cs`**

```csharp
using System;

namespace ConceptGames.Example
{
    /// <summary>The model as the presenter sees it. It cannot tell whether a class or an entity is behind it.</summary>
    public interface IStamina
    {
        event Action Changed;

        float Current { get; }
        float Max { get; }
        bool IsResting { get; }

        void Rest();
    }
}
```

**`Stamina.cs`**

```csharp
using System;

namespace ConceptGames.Example
{
    /// <summary>The model as a plain class: it owns the state and applies the rules. Its owner calls Tick.</summary>
    public sealed class Stamina : IStamina
    {
        private readonly StaminaSettings settings;

        public Stamina(in StaminaSettings settings, float current)
        {
            this.settings = settings;
            Current = current;
        }

        public event Action Changed;

        public float Current { get; private set; }
        public float Max => settings.Max;
        public bool IsResting { get; private set; }

        public void Rest()
        {
            if (IsResting || !StaminaRules.CanRest(Current, settings))
            {
                return;
            }
            IsResting = true;
            Changed?.Invoke();
        }

        public void Tick(float deltaSeconds)
        {
            if (!IsResting)
            {
                return;
            }
            Current = StaminaRules.Recover(Current, settings, deltaSeconds);
            IsResting = StaminaRules.CanRest(Current, settings);
            Changed?.Invoke();
        }
    }
}
```

### View model and mapper

**`StaminaViewModel.cs`**

```csharp
using System;

namespace ConceptGames.Example
{
    /// <summary>Exactly what is on screen, already rounded. Equal view models look the same, so the second is not drawn.</summary>
    public readonly struct StaminaViewModel : IEquatable<StaminaViewModel>
    {
        public StaminaViewModel(int percent, bool isLow, bool canRest)
        {
            Percent = percent;
            IsLow = isLow;
            CanRest = canRest;
        }

        public int Percent { get; }
        public bool IsLow { get; }
        public bool CanRest { get; }

        public bool Equals(StaminaViewModel other)
        {
            return Percent == other.Percent && IsLow == other.IsLow && CanRest == other.CanRest;
        }

        public override bool Equals(object obj) => obj is StaminaViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Percent, IsLow, CanRest);
    }
}
```

**`StaminaViewModelMapper.cs`**

```csharp
using UnityEngine;

namespace ConceptGames.Example
{
    /// <summary>Model in, view model out. Every decision about how a value is shown is here and nowhere else.</summary>
    public static class StaminaViewModelMapper
    {
        public static StaminaViewModel Map(IStamina model, float lowShare)
        {
            float share = model.Current / model.Max;
            bool canRest = !model.IsResting && share < 1f;
            return new StaminaViewModel(Mathf.RoundToInt(share * 100f), share < lowShare, canRest);
        }
    }
}
```

### View

**`IStaminaView.cs`**

```csharp
using System;

namespace ConceptGames.Example
{
    /// <summary>What the presenter may ask of the screen. The tests use a fake one.</summary>
    public interface IStaminaView
    {
        event Action RestRequested;

        void Render(in StaminaViewModel viewModel);
    }
}
```

**`StaminaView.cs`**

```csharp
using System;
using UnityEngine.UIElements;

namespace ConceptGames.Example
{
    /// <summary>Knows the UXML and nothing about the game: it shows a view model and reports what was pressed.</summary>
    public sealed class StaminaView : IStaminaView, IDisposable
    {
        private const string LowClass = "stamina--low";

        private readonly VisualElement panel;
        private readonly ProgressBar bar;
        private readonly Button rest;

        public StaminaView(VisualElement root)
        {
            panel = root.Q("stamina");
            bar = root.Q<ProgressBar>("staminaBar");
            rest = root.Q<Button>("staminaRest");
            rest.clicked += OnRestClicked;
        }

        public event Action RestRequested;

        public void Render(in StaminaViewModel viewModel)
        {
            bar.value = viewModel.Percent;
            bar.title = $"{viewModel.Percent}%";
            panel.EnableInClassList(LowClass, viewModel.IsLow);
            rest.SetEnabled(viewModel.CanRest);
        }

        public void Dispose() => rest.clicked -= OnRestClicked;

        private void OnRestClicked() => RestRequested?.Invoke();
    }
}
```

### Presenter and view controller

**`StaminaPresenter.cs`**

```csharp
using System;

namespace ConceptGames.Example
{
    /// <summary>Between the two: a changed model becomes a new picture, a press becomes a call on the model.</summary>
    public sealed class StaminaPresenter : IDisposable
    {
        private readonly IStamina model;
        private readonly IStaminaView view;
        private readonly float lowShare;
        private StaminaViewModel shown;

        public StaminaPresenter(IStamina model, IStaminaView view, float lowShare)
        {
            this.model = model;
            this.view = view;
            this.lowShare = lowShare;
            model.Changed += OnModelChanged;
            view.RestRequested += OnRestRequested;
            shown = StaminaViewModelMapper.Map(model, lowShare);
            view.Render(shown);
        }

        public void Dispose()
        {
            model.Changed -= OnModelChanged;
            view.RestRequested -= OnRestRequested;
        }

        private void OnModelChanged()
        {
            StaminaViewModel next = StaminaViewModelMapper.Map(model, lowShare);
            if (next.Equals(shown))
            {
                return;
            }
            shown = next;
            view.Render(next);
        }

        private void OnRestRequested() => model.Rest();
    }
}
```

**`StaminaViewController.cs`**

```csharp
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames.Example
{
    /// <summary>The only MonoBehaviour of the screen. It holds the references, and makes and clears the rest.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class StaminaViewController : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private StaminaConfig config;

        private IStamina model;
        private StaminaView view;
        private StaminaPresenter presenter;

        /// <summary>Called once by the component that puts the game together.</summary>
        public void Bind(IStamina stamina)
        {
            model = stamina;
            if (isActiveAndEnabled)
            {
                Open();
            }
        }

        // UIDocument makes a new tree every time it is enabled, so the view is made anew as well
        private void OnEnable() => Open();

        private void OnDisable() => Close();

        private void Open()
        {
            Close();
            if (model == null)
            {
                return;
            }
            view = new StaminaView(document.rootVisualElement);
            presenter = new StaminaPresenter(model, view, config.LowShare);
        }

        private void Close()
        {
            presenter?.Dispose();
            view?.Dispose();
            presenter = null;
            view = null;
        }
    }
}
```

The component that puts the game together owns the model:

```csharp
stamina = new Stamina(staminaConfig.ToSettings(), 100f);
staminaScreen.Bind(stamina);
// and in Update: stamina.Tick(Time.deltaTime);
```

### Test

**`StaminaPresenterTests.cs`**

```csharp
using System;
using NUnit.Framework;

namespace ConceptGames.Example.Tests
{
    public sealed class StaminaPresenterTests
    {
        private static readonly StaminaSettings Settings = new StaminaSettings { Max = 100f, RecoveryPerSecond = 10f };

        [Test]
        public void Rest_WhenPressed_RecoversAndDrawsOnlyVisibleChanges()
        {
            Stamina model = new Stamina(Settings, 20f);
            FakeView view = new FakeView();
            using StaminaPresenter presenter = new StaminaPresenter(model, view, 0.25f);
            Assert.That(view.Shown.IsLow, Is.True);

            view.PressRest();
            model.Tick(0.01f);      // 20.1 points still reads 20 %
            Assert.That(view.RenderCount, Is.EqualTo(2), "the first picture, and the button that went grey");

            model.Tick(1f);
            Assert.That(view.Shown.Percent, Is.EqualTo(30));
            Assert.That(view.Shown.IsLow, Is.False);
        }

        [Test]
        public void Dispose_StopsListening()
        {
            Stamina model = new Stamina(Settings, 20f);
            FakeView view = new FakeView();
            new StaminaPresenter(model, view, 0.25f).Dispose();

            view.PressRest();

            Assert.That(model.IsResting, Is.False);
        }

        private sealed class FakeView : IStaminaView
        {
            public event Action RestRequested;

            public StaminaViewModel Shown { get; private set; }
            public int RenderCount { get; private set; }

            public void Render(in StaminaViewModel viewModel)
            {
                Shown = viewModel;
                RenderCount++;
            }

            public void PressRest() => RestRequested?.Invoke();
        }
    }
}
```

## The same with ECS

Only the model is replaced. `StaminaRules`, the view model, the mapper, the presenter and the view above are used unchanged. The owner calls `staminaScreen.Bind(new EntityStamina(entityManager, entity))`, and `Refresh` once per frame.

**`StaminaComponents.cs`**

```csharp
using Unity.Entities;

namespace ConceptGames.Example.Ecs
{
    public struct StaminaState : IComponentData
    {
        public float Current;
        public bool IsResting;
    }

    public struct StaminaSettingsData : IComponentData
    {
        public StaminaSettings Value;
    }

    /// <summary>A command. Switching it on and off is not a structural change, so the screen may do it at any time.</summary>
    public struct RestRequest : IComponentData, IEnableableComponent
    {
    }
}
```

**`StaminaAuthoring.cs`**

```csharp
using Unity.Entities;
using UnityEngine;

namespace ConceptGames.Example.Ecs
{
    public sealed class StaminaAuthoring : MonoBehaviour
    {
        [SerializeField] private StaminaConfig config;

        private sealed class StaminaBaker : Baker<StaminaAuthoring>
        {
            public override void Bake(StaminaAuthoring authoring)
            {
                DependsOn(authoring.config);        // bake again when somebody edits the asset
                if (authoring.config == null)
                {
                    return;
                }
                StaminaSettings settings = authoring.config.ToSettings();
                Entity entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new StaminaSettingsData { Value = settings });
                AddComponent(entity, new StaminaState { Current = settings.Max });
                AddComponent<RestRequest>(entity);
                SetComponentEnabled<RestRequest>(entity, false);
            }
        }
    }
}
```

**`StaminaSystem.cs`**

```csharp
using Unity.Burst;
using Unity.Entities;

namespace ConceptGames.Example.Ecs
{
    /// <summary>Does what Stamina.Rest and Stamina.Tick do, with the same rules, for every entity that has stamina.</summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct StaminaSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float deltaSeconds = SystemAPI.Time.DeltaTime;
            foreach (var (stamina, settings, request) in
                SystemAPI.Query<RefRW<StaminaState>, RefRO<StaminaSettingsData>, EnabledRefRW<RestRequest>>()
                    .WithPresent<RestRequest>())
            {
                StaminaSettings numbers = settings.ValueRO.Value;
                bool wantsRest = request.ValueRO || stamina.ValueRO.IsResting;
                request.ValueRW = false;
                if (!wantsRest)
                {
                    continue;
                }
                float current = StaminaRules.Recover(stamina.ValueRO.Current, numbers, deltaSeconds);
                stamina.ValueRW.Current = current;
                stamina.ValueRW.IsResting = StaminaRules.CanRest(current, numbers);
            }
        }
    }
}
```

**`EntityStamina.cs`**

```csharp
using System;
using Unity.Entities;

namespace ConceptGames.Example.Ecs
{
    /// <summary>
    /// The bridge: one entity seen as the model. The presenter, the mapper and the view stay exactly as they are.
    /// Its owner calls Refresh once per frame, in LateUpdate, and drops it before the entity or the world goes.
    /// </summary>
    public sealed class EntityStamina : IStamina
    {
        private readonly EntityManager entities;
        private readonly Entity entity;
        private StaminaState state;

        public EntityStamina(EntityManager entities, Entity entity)
        {
            this.entities = entities;
            this.entity = entity;
            state = entities.GetComponentData<StaminaState>(entity);
            Max = entities.GetComponentData<StaminaSettingsData>(entity).Value.Max;
        }

        public event Action Changed;

        public float Current => state.Current;
        public float Max { get; }
        public bool IsResting => state.IsResting;

        public void Rest() => entities.SetComponentEnabled<RestRequest>(entity, true);

        public void Refresh()
        {
            StaminaState next = entities.GetComponentData<StaminaState>(entity);
            if (next.Current == state.Current && next.IsResting == state.IsResting)
            {
                return;
            }
            state = next;
            Changed?.Invoke();
        }
    }
}
```

## Older code

Most code is from before these rules. For example, screens such as `SandboxHud` read the game and draw at the same time. That is not a fault to repair in passing: a screen moves to this architecture when a task is about that screen, with its tests passing before and after.
