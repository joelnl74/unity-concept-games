# Orangutan Sandbox: where it stands

Work in progress on the branch `claude/orangutan-style-a`. All pictures come from the running game.

**This version needs Unity 6000.7.1f1.** The first time you open it, Unity imports everything again, which takes a while.

## Play it

The Windows build for playing together is on the [releases page](https://github.com/joelnl74/unity-concept-games/releases): unpack, start `Orangutan.exe`, one of you hosts a private game and sends the code to the other. No account needed; playing alone also works without internet. From playtest 2 on, Unity's own analytics and engine diagnostics are switched off, and a build stops if they come back. The source here has no link to a cloud project, so playing over the internet needs your own; two windows on one computer work as they are.

## In this version

| | |
|---|---|
| ![Both orangutans dressed](status/next_partner_clothes.jpg) **New: private games over the internet** with a six-character code. Join late, join again after a crash, and see what your partner wears. | ![Street at night](status/next_night_life.jpg) **New: night life.** In the evening most people go home, and gulls sleep on lamps and posts. |
| ![Both orangutans climbing the café](status/climbing_two.jpg) **Free climbing** on nearly every wall, tree, pole and edge, without placed hooks. Two players see each other climb. | ![Clothes](status/next_clothes.jpg) **Eight things to wear**, hidden around the town. They stay on while climbing, sitting and swinging. |
| ![Waving, laughing, sitting, dangling](status/next_animations.jpg) **More character.** Waves, laughs, sits down, scratches, somersaults. | ![Two orangutans in the cart](status/shared_cart.jpg) **Two players share the town.** Cart, items, people, gulls, the stunt and the hour are the same for both. Playing alone starts at once, offline. |
| ![Sunset](status/sunset.jpg) **Day and night.** Sky, light, lamps and ambience change with the hour. | ![Rooftops](status/rooftop.jpg) **Rooftops and harbour.** |
| ![Giving a camera back](status/give_back.jpg) **People and gulls.** Take somebody's camera, give it back, or let the gulls steal food. | ![Splash in the bay](status/effects.jpg) **Effects** made with VFX Graph. |

Also new:

- If the host leaves or crashes, the other one plays on alone. If the guest crashes, they come back with the same code.
- The camera goes round things that stand in the way and no longer jumps when a hold is lost.
- Dropping into the golf cart always works, people walk round the orangutan instead of pushing it, and awnings are easier to hold on to.
- Unity 6.7 and Netcode for GameObjects 3.

Menus and HUD run on UI Toolkit and the Input System, with keyboard, mouse and controller, in the Hub and the other two games as well.

## Tests

Run on 31 December 2026 with Unity 6000.7.1f1:

| Tests | Passed | Failed |
|---|---|---|
| Editor tests | 135 of 135 | 0 |
| Play tests: menus, HUD, input, texts, pictures, private games and two players | 162 of 162 | 0 |
| Windows build, two windows on one computer over the internet service: five minutes with cart, walking, clothes and climbing; and the unpacked download itself | both runs | 0 |
| Play tests of the whole game (town, climbing, stunt, clothes, camera, people, the other two games), run on this version before the online part was added | 458 of 458, one more skipped on purpose | 0 |

Not tested yet: two computers in two homes, losing the internet in the middle of a game, and games of more than five minutes. Each player still earns clothes for themselves.

Known: leaves of a street tree fill the picture for a moment on the leap to the café awning.

## Coming next

Finished in their own copies, now being joined and tested:

| | |
|---|---|
| ![Street with new trees and signs](status/next_street.jpg) **A tidier, richer town.** Odd bars became signs, arches and pergolas; new trees, road and shops you can see into. | ![Harbour with a lighthouse](status/next_harbour.jpg) **New harbour**, lighthouse, golf course, treehouse and 16 hidden finds. |

After that:

- Shops you can walk into, with coins from stunts, buying and selling, and new outfits that are only for sale.
- Swinging and moving along edges by hand.
- One folder per system, and the town split into separate prefabs.
- A supermarket, and a settings page for keys, sensitivity and vibration.
