---
paths:
  - "Assets/**/*.{cs,uxml}"
---

# Architecture: Model, View, Presenter with view models

One pattern for every screen, HUD part and menu: MVP with a passive view. A complete example that compiles is in `Docs/CODE_GUIDELINES.md`.

```
Config (ScriptableObject)
   |  numbers
   v
Model --Changed--> Presenter --ViewModelMapper--> ViewModel --Render--> View (UXML, USS)
   ^                  |  ^                                               |
   +---- method ------+  +------------------- event --------------------+

ViewController (MonoBehaviour): makes the View and the Presenter, and clears them
```

## Who does what

| Part | Is | Does | Never |
|---|---|---|---|
| `XConfig` | ScriptableObject | Numbers and texts from designers | Changes while playing |
| `XRules` | static class, no state | The calculations, shared by class and ECS | Touches scene, time or input by itself |
| `X` and `IX` | plain C# class and its interface | Owns the state, applies the rules, raises `Changed` | Knows a view, a key or a colour |
| `XViewModel` | `readonly struct`, `IEquatable` | Exactly what is on screen: rounded, in the right words | Holds a model, asset, entity or Unity object |
| `XViewModelMapper` | static class | Model to view model, and nothing else | Keeps state or changes something |
| `XView` and `IXView` | plain C# class around a `VisualElement` | `Render(viewModel)`; raises events such as `RestRequested` | Makes decisions or reads the model |
| `XPresenter` | plain C# class, `IDisposable` | Listens to both sides, maps, renders only what changed, calls the model | Uses `VisualElement`, `GameObject` or `Entity` |
| `XViewController` | MonoBehaviour | References, `Bind(model)`, makes and disposes of the rest in `OnEnable`/`OnDisable` | Contains game rules or formatting |

## Rules

- References go one way: View and Model do not know the Presenter or each other.
- The view reports what the player wants (`BuyRequested`), not what must happen (`TakeCoins`).
- Changes that belong together are one call on the model (`TryBuy`), so that they both happen or neither does.
- A value that changes all the time is rounded in the view model to what can be seen. Is the new view model equal to the last one? Then do not render: that keeps the HUD free of garbage. Such a view model holds the number, and the view makes the text in `Render`.
- One presenter per screen. Screens talk through a model or through the component that opens them, not to each other.
- Lists: the view model holds an array of row view models; the view reuses its rows.
- UI Toolkit data binding only for settings-like forms. Not beside a presenter that writes the same element.

## How much of it

- Shows or changes game state: all parts. They are small, and may share a folder: `Scripts/<System>/UI/`.
- Pure decoration or a fixed text: only a view.
- Something in the world (cart, gull, door): no view model. A MonoBehaviour as adapter, rules in a plain class, numbers in a config, and `Changed` events for sound and effects.
- Used by a single class and with no second version or test double in sight: no interface.
- `XController` without "View" is something that moves in the world, such as `OrangutanController`. A screen's is always `XViewController`.
- No dependency injection framework, event bus or service locator. The component that puts the game together hands things over.

## With ECS

Only the model changes. Components hold the state, systems apply the same `XRules`, and one bridge class implements `IX` for the presenter. Presenter, mapper, view model and view stay exactly the same. See `.claude/rules/dots.md`.
