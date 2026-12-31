# Orangutan Sandbox: where it stands

Work in progress on the branch `claude/orangutan-style-a`. All pictures come from the running game.

**This version needs Unity 6000.7.1f1.** The first time you open it, Unity imports everything again, which takes a while.

## Play it

The Windows build for playing together is on the [releases page](https://github.com/joelnl74/unity-concept-games/releases): unpack, start `Orangutan.exe`, one of you hosts a private game and sends the code to the other. No account needed; playing alone also works without internet. From playtest 2 on, Unity's own analytics and engine diagnostics are switched off, and a build stops if they come back. The source here has no link to a cloud project, so playing over the internet needs your own; two windows on one computer work as they are.

**Newest build: [playtest 3](https://github.com/joelnl74/unity-concept-games/releases/tag/orangutan-playtest-3)**, made from this version.

## In this version

| | |
|---|---|
| ![Treehouse](status/town_treehouse.jpg) **New: the treehouse**, with a climbing line from the trail over the branches to the house. | ![Marina](status/town_marina.jpg) **New: the marina.** Climb the pier, swing along the crane arm, leap to the boat shed. |
| ![Golf course](status/town_golf.jpg) **New: the golf course.** Vault the fences, swing from the shelter to the trees, leap out of the moving cart. | ![Supermarket in the evening](status/town_market.jpg) **New: the supermarket** in its place at the end of the street. |
| ![Supermarket checkout](status/market_checkout.jpg) **New: shop at the checkout.** Buy fruit and bread, or sell the fruit you found. | ![Display settings](status/settings_display.jpg) **New: graphics quality** in three levels, vertical sync, frame limit and resolution. |
| ![Two players climbing](status/climbing_two.jpg) **New: swinging keeps its speed** from hold to hold, and you move along edges by hand. Your partner sees it. | ![Street](status/town_street.jpg) **A tidy, rich street** and 16 hidden finds. |
| ![Inside the shops](status/shops.jpg) **Five more shops to walk into.** Earn coins, buy and sell, and try on outfits that are only for sale. | ![Two players in front of the bakery](status/shop_hat.jpg) **Your partner sees what you buy** and wear, at once. |
| ![Both orangutans dressed](status/next_partner_clothes.jpg) **Private games over the internet** with a six-character code. Join at any moment, join again after a crash. | ![Two orangutans in the cart](status/shared_cart.jpg) **Two players share the town.** Cart, items, people, gulls, the stunt and the hour are the same for both. Playing alone starts at once, offline. |
| ![Street at night](status/next_night_life.jpg) **Night life.** In the evening most people go home, and gulls sleep on lamps and posts. | ![Sunset](status/sunset.jpg) **Day and night.** Sky, light, lamps and ambience change with the hour. |
| ![Clothes](status/next_clothes.jpg) **Eight things to wear**, hidden around the town. They stay on while climbing, sitting and swinging. | ![Waving, laughing, sitting, dangling](status/next_animations.jpg) **More character.** Waves, laughs, sits down, scratches, somersaults. |
| ![Giving a camera back](status/give_back.jpg) **People and gulls.** Take somebody's camera, give it back, or let the gulls steal food. | ![Harbour in the evening](status/town_harbour.jpg) **Harbour**, with a lighthouse and boats. |

Also new:

- The camera sees through or goes round lamps, counters and boats in tight places.
- Joining while the host is still loading the town works; it could break the connection before.
- Shoppers and passers-by find their way round shelves and walls.
- Things far away are drawn more simply, which roughly halves the work for the graphics card in the street.
- Unity 6.7 and Netcode for GameObjects 3.

Menus and HUD run on UI Toolkit and the Input System, with keyboard, mouse and controller, in the Hub and the other two games as well.

## Tests

Run on 31 December 2026 with Unity 6000.7.1f1:

| | Result |
|---|---|
| Game tests, in three parts at the same time | 954 of 962 passed, 6 failed, 2 skipped on purpose. Four of the six passed when repeated; the other two are the camera jumps under Known. |
| Once more around the treehouse, after its last repair | 145 of 148 passed, 2 failed, 1 skipped on purpose. One passed when repeated; the other is the hang in the air under Known. |
| Editor tests | 158 of 158 passed |
| The released package over the internet, two windows on one computer | Passed: playing together, and joining while the host still loads, 4 of 4 at the first try. About 33 to 51 ms there and back. |
| The released package, playing alone | No connection to the internet in 132 seconds |

Not tested yet: two computers in two homes, losing the internet in the middle of a game, long online games and real controllers. Each player still earns clothes for themselves.

Known:

- After bumping into something in the middle of a leap, the orangutan can hang still in the air for a moment.
- The camera sometimes jumps when you drop from the hoist, and in the marina shed.
- In one climbing pose an arm can go through the head for a moment.
- At one hold by the treehouse railing the body cuts a little into the wood.
- In the evening a few people stay on the beach instead of going home.
- Now and then a caretaker does not put back a bin that landed on a planter.

## Coming next

- A can of beer to drink, and an orangutan with one on a beach chair on the first screen.
- Landing with a roll, last-moment catches and going from one edge to the next.
- One folder per system, and the town split into separate prefabs.
- A round of play testing and improvements, then a trailer.
