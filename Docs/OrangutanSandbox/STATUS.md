# Orangutan Sandbox: where it stands

Work in progress on the branch `claude/orangutan-style-a`. All pictures come from the running game.

**This version needs Unity 6000.7.1f1.** The first time you open it, Unity imports everything again, which takes a while.

## Play it

The Windows build for playing together is on the [releases page](https://github.com/joelnl74/unity-concept-games/releases): unpack, start `Orangutan.exe`, one of you hosts a private game and sends the code to the other. No account needed; playing alone also works without internet. From playtest 2 on, Unity's own analytics and engine diagnostics are switched off, and a build stops if they come back. The source here has no link to a cloud project, so playing over the internet needs your own; two windows on one computer work as they are.

The builds there are older than this source: playtest 2 has online play, but not yet the town, shops and hints below.

## In this version

| | |
|---|---|
| ![Street](status/town_street.jpg) **New: a tidier, richer town.** Signs, arches and pergolas instead of loose bars, new trees and road, and 16 hidden finds. | ![Harbour in the evening](status/town_harbour.jpg) **New harbour**, with a lighthouse, a golf course and a treehouse around the town. |
| ![Inside the shops](status/shops.jpg) **New: five shops to walk into.** Earn coins, buy and sell things, and try on outfits that are only for sale. | ![Two players in front of the bakery](status/shop_hat.jpg) **Your partner sees what you buy** and wear, at once. |
| ![Hints while driving](status/guidance.jpg) **New: hints that fit what you do**, one at a time, and the way to the parking spot. | **New: a settings page** for keys, sensitivity, vibration, text size and contrast, and a new first screen with both orangutans. |
| ![Both orangutans dressed](status/next_partner_clothes.jpg) **Private games over the internet** with a six-character code. Join late, join again after a crash, and see what your partner wears. | ![Street at night](status/next_night_life.jpg) **Night life.** In the evening most people go home, and gulls sleep on lamps and posts. |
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

| Tests | Result |
|---|---|
| Editor tests | 152 of 152 passed |
| All play tests of the version with town and shops | 595 of 600 passed, 1 skipped on purpose, 4 failed |
| Play tests repeated afterwards on the parts that changed since: hints, texts, shops, clothes, gulls, menus, online play, marina and golf | all passed (81 and 107 in two runs) |
| Windows build in two windows: buying a hat and a doughnut, seen by both | passed |
| Playtest 2, two windows on one computer over the internet service: four games in a row and a longer one | passed |

Of the four failures, two are solved. The other two are still open: the arms go through the head for a moment in one climbing pose, and one camera test still looks for holds that the new town no longer has.

Not tested yet: two computers in two homes, losing the internet in the middle of a game, long online games and real controllers. Each player still earns clothes for themselves.

Known: leaves of a street tree fill the picture for a moment on the leap to the café awning, and the camera can lose the orangutan in the corner of a shop. Both are being worked on.

## Coming next

These routes are finished as separate modules in this source and are placed in the town next:

| | |
|---|---|
| ![Marina](status/marina_line.jpg) **Marina:** climb the pier, swing along the crane arm, leap to the boat shed. | ![Golf course](status/golf_line.jpg) **Golf course:** vault, swing from the shelter to the trees, leap out of the moving cart. |

After that:

- The supermarket in its place in the town, and the route around the treehouse, whose house is being rebuilt.
- Swinging that keeps its speed, and moving along edges by hand.
- One folder per system, and the town split into separate prefabs.
- A round of play testing and improvements, then a trailer.
