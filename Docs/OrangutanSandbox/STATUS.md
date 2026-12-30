# Orangutan Sandbox: where it stands

Work in progress on the branch `claude/orangutan-style-a`. All pictures come from the running game.

**This version needs Unity 6000.7.1f1.** The first time you open it, Unity imports everything again, which takes a while.

## In this version

| | |
|---|---|
| ![Both orangutans climbing the café](status/climbing_two.jpg) **New: free climbing** on nearly every wall, tree, pole and edge, without placed hooks. Two players see each other climb. | ![Clothes](status/next_clothes.jpg) **New: eight things to wear**, hidden around the town. They stay on while climbing, sitting and swinging. |
| ![Waving, laughing, sitting, dangling](status/next_animations.jpg) **New: more character.** Waves, laughs, sits down, scratches, somersaults. | ![Two orangutans in the cart](status/shared_cart.jpg) **Two players share the town.** Cart, items, people, gulls, the stunt and the hour are the same for both. Playing alone starts at once, offline. |
| ![Sunset](status/sunset.jpg) **Day and night.** Sky, light, lamps and ambience change with the hour. | ![Rooftops](status/rooftop.jpg) **Rooftops and harbour.** |
| ![Giving a camera back](status/give_back.jpg) **People and gulls.** Take somebody's camera, give it back, or let the gulls steal food. | ![Splash in the bay](status/effects.jpg) **Effects** made with VFX Graph. |

Also new:

- The camera goes round things that stand in the way and no longer jumps when a hold is lost.
- Dropping into the golf cart always works, people walk round the orangutan instead of pushing it, and awnings are easier to hold on to.
- Unity 6.7 and Netcode for GameObjects 3.

Menus and HUD run on UI Toolkit and the Input System, with keyboard, mouse and controller, in the Hub and the other two games as well.

## Tests

Run on 31 December 2026 with Unity 6000.7.1f1, all on this version:

| Tests | Passed | Failed |
|---|---|---|
| Editor tests | 105 of 105 | 0 |
| Play tests: town, climbing, stunt, clothes, camera, people, menus, the other two games | 452 of 452, one more skipped on purpose | 0 |
| Two-player tests | 41 of 41 | 0 |
| Windows build, two real windows: climbing, cart and items, rooftop stunt | all four runs, one of them with a slow connection that loses 2 % | 0 |

Known: a two-player game cannot be joined once it is being played, and a partner whose game crashes disappears only after about 30 seconds. Both are solved in the next version. Leaves of a street tree fill the picture for a moment on the leap to the café awning.

## Coming next

Finished in their own copies, now being joined and tested:

| | |
|---|---|
| ![Street with new trees and signs](status/next_street.jpg) **A tidier, richer town.** Odd bars became signs, arches and pergolas; new trees, road and shops you can see into. | ![Harbour with a lighthouse](status/next_harbour.jpg) **New harbour**, lighthouse, golf course, treehouse and 16 hidden finds. |
| ![Both orangutans dressed](status/next_partner_clothes.jpg) **Join a running game**, and see what your partner wears. | ![Street at night](status/next_night_life.jpg) **Night life.** Most people go home, gulls sleep on lamps and posts. |

After that:

- Shops you can walk into, with coins from stunts, buying and selling, and new outfits that are only for sale.
- Swinging and moving along edges by hand.
- One folder per system, and the town split into separate prefabs.
- Playing over the internet, in private games by invite.
