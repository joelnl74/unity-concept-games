# Orangutan Sandbox: where it stands

Work in progress on the branch `claude/orangutan-style-a`. All pictures come from the running game.

## In this version

| | |
|---|---|
| ![Two orangutans in the street](status/two_players.jpg) **Two players.** Two orangutans in the same street, each moved by its own player. Playing alone still starts at once, offline. | ![Running on all fours](status/running.jpg) **New orangutan.** New model, walks and runs on all fours, puts hands and feet on kerbs and slopes. |
| ![Sunset](status/sunset.jpg) **Day and night.** Sky, light, lamps and ambience change with the hour, the same for both players. | ![Night](status/night.jpg) **Night at 23:00.** |
| ![Bookshop](status/bookstore.jpg) **New shops.** Books, Outfitter, Bakery and Boathouse. | ![Rooftops](status/rooftop.jpg) **Rooftops and harbour.** |
| ![Giving a camera back](status/give_back.jpg) **People and gulls.** Take somebody's camera, give it back, or let the gulls steal food. | ![Wardrobe](status/wardrobe.jpg) **Harbor Cap.** Find it, wear it, change it in the wardrobe. |

Menus and HUD run on UI Toolkit and the Input System, with keyboard, mouse and controller, in the Hub and the other two games as well.

## Tests

Run on 31 December 2026 with Unity 6000.5.2f1:

- Editor tests: 90 of 90 passed.
- Play tests: 357 passed, 1 skipped, 2 failed. The larger part ran on this version, the menu, people, hub and two-player suites on the version just before it.
- The two failures: one two-player test gives the first loading of the town only 20 seconds, which was too short on a busy PC. In the settings screen a test's click on "screen shake" does not register after the Clean The Flue tests; the cause is being looked for.

## Not in this version yet

- **Shared cart, items and people for two players.** Today each player sees the other, but the cart, items and people are not shared.
- **Free climbing.** Works in its own copy and comes next:

  ![Climbing round a corner](status/next_climbing.jpg)
- Unity 6.7 upgrade, cleaner rooftops with fewer odd bars, new lighting and trees, effects, more clothes, more animations.
- One folder per system, and the town split into separate prefabs.
- Playing over the internet: needs the Unity Cloud link.
