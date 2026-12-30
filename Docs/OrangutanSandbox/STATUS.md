# Orangutan Sandbox: where it stands

Work in progress on the branch `claude/orangutan-style-a`. All pictures come from the running game.

## In this version

| | |
|---|---|
| ![Two orangutans in the cart](status/shared_cart.jpg) **New: two players share the town.** The cart, items, people, gulls, the stunt and the hour are the same for both. Playing alone still starts at once, offline. | ![Player 1 picks up a box while player 2 watches](status/shared_items.jpg) **New: carry and throw things together.** What one player picks up or throws, the other sees. |
| ![Splash in the bay](status/effects.jpg) **New: effects.** Dust, splashes, feathers and bits of food, made with VFX Graph. Much lighter to draw than the old ones. | ![Running on all fours](status/running.jpg) **New orangutan.** Walks and runs on all fours, puts hands and feet on kerbs and slopes. |
| ![Sunset](status/sunset.jpg) **Day and night.** Sky, light, lamps and ambience change with the hour, the same for both players. | ![Night](status/night.jpg) **Night at 23:00.** |
| ![Bookshop](status/bookstore.jpg) **New shops.** Books, Outfitter, Bakery and Boathouse. | ![Rooftops](status/rooftop.jpg) **Rooftops and harbour.** |
| ![Giving a camera back](status/give_back.jpg) **People and gulls.** Take somebody's camera, give it back, or let the gulls steal food. | ![Wardrobe](status/wardrobe.jpg) **Harbor Cap.** Find it, wear it, change it in the wardrobe. |

Menus and HUD run on UI Toolkit and the Input System, with keyboard, mouse and controller, in the Hub and the other two games as well.

## Tests

Run on 31 December 2026 with Unity 6000.5.2f1, all on this version:

- Editor tests: 101 of 101 passed.
- Play tests: 373 passed, 1 skipped on purpose, 0 failed. The two tests that failed in the first push are fixed.
- Two players were also checked in two real windows on one PC, directly and with an artificially slow connection.

Known: brown patches in the ring on the water after a splash (already fixed in the next version). A two-player game cannot be joined once it is being played, and a partner whose game crashes disappears only after about 30 seconds.

## Coming next

Finished in their own copies, now being joined and tested on **Unity 6.7** (the next push needs Unity 6000.7.1f1):

| | |
|---|---|
| ![Climbing round a corner](status/next_climbing.jpg) **Free climbing** on nearly every wall, tree, pole and edge. | ![Clothes](status/next_clothes.jpg) **Eight things to wear**, hidden around the town. |
| ![Waving, laughing, sitting, dangling](status/next_animations.jpg) **More character:** waving, laughing, sitting, somersaults. | **Camera** that keeps the orangutan in view, a golf course, a treehouse, 16 hidden finds. |

After that:

- Cleaner rooftops with fewer odd bars, people and gulls that settle down at night.
- One folder per system, and the town split into separate prefabs.
- Playing over the internet: needs the Unity Cloud link.
