# Orangutan Sandbox: where it stands

Work in progress on the branch `claude/orangutan-style-a`. All pictures come from the running game.

**This version needs Unity 6000.7.1f1.** The first time you open it, Unity imports everything again, which takes a while.

## Play it

The Windows build for playing together is on the [releases page](https://github.com/joelnl74/unity-concept-games/releases): unpack, start `Orangutan.exe`, one of you hosts a private game and sends the code to the other. No account needed; playing alone also works without internet. From playtest 2 on, Unity's own analytics and engine diagnostics are switched off, and a build stops if they come back. The source here has no link to a cloud project, so playing over the internet needs your own; two windows on one computer work as they are.

**Newest build: [playtest 4](https://github.com/joelnl74/unity-concept-games/releases/tag/orangutan-playtest-4)**, made from this version.

## In this version

| | |
|---|---|
| ![Upgrades for the treehouse](status/treehouse_home.jpg) **New: your own treehouse.** Build a tool rack, a cart ramp and a luggage lift with your coins and choose decorations. It is still there the next time you start. | ![First screen](status/first_screen.jpg) **New: the first screen**, with the town as it is now and somebody taking it easy. |
| ![Drinking a can](status/can_of_beer.jpg) **New: a can of beer.** Pick one up and drink it; your partner sees it. | ![Docks](status/town_harbour.jpg) **New: walk down to all three docks**, without jumping, right to the end. |
| ![Treehouse](status/town_treehouse.jpg) **The treehouse**, with a climbing line from the trail over the branches to the house. | ![Marina](status/town_marina.jpg) **The marina.** Climb the pier, swing along the crane arm, leap to the boat shed. |
| ![Golf course](status/town_golf.jpg) **The golf course.** Vault the fences, swing from the shelter to the trees, leap out of the moving cart. | ![Supermarket in the evening](status/town_market.jpg) **The supermarket** in its place at the end of the street. |
| ![Supermarket checkout](status/market_checkout.jpg) **Shop at the checkout.** Buy fruit and bread, or sell the fruit you found. | ![Display settings](status/settings_display.jpg) **Graphics quality** in three levels, vertical sync, frame limit and resolution. |
| ![Two players climbing](status/climbing_two.jpg) **Swinging keeps its speed** from hold to hold, and you move along edges by hand. Your partner sees it. | ![Street](status/town_street.jpg) **A tidy, rich street** and 16 hidden finds. |
| ![Inside the shops](status/shops.jpg) **Five more shops to walk into.** Earn coins, buy and sell, and try on outfits that are only for sale. | ![Two players in front of the bakery](status/shop_hat.jpg) **Your partner sees what you buy** and wear, at once. |
| ![Both orangutans dressed](status/next_partner_clothes.jpg) **Private games over the internet** with a six-character code. Join at any moment, join again after a crash. | ![Two orangutans in the cart](status/shared_cart.jpg) **Two players share the town.** Cart, items, people, gulls, the stunt and the hour are the same for both. Playing alone starts at once, offline. |
| ![Street at night](status/next_night_life.jpg) **Night life.** In the evening most people go home, and gulls sleep on lamps and posts. | ![Sunset](status/sunset.jpg) **Day and night.** Sky, light, lamps and ambience change with the hour. |
| ![Clothes](status/next_clothes.jpg) **Eight things to wear**, hidden around the town. They stay on while climbing, sitting and swinging. | ![Waving, laughing, sitting, dangling](status/next_animations.jpg) **More character.** Waves, laughs, sits down, scratches, somersaults. |
| ![Giving a camera back](status/give_back.jpg) **People and gulls.** Take somebody's camera, give it back, or let the gulls steal food. | |

Also new:

- A round of repairs on the models: roofs, lamps, shops, boats and loose props no longer float, flicker or show holes.
- Roads, paths and lawn run on without gaps or steps.
- Everything on the menus and the HUD lines up, and coins you earn appear next to your balance.
- The first screen, the pause menu and the code page work with a controller; key hints follow what you hold.
- The camera comes in before the orangutan runs round a corner, and stays calmer between crates.
- He climbs round deep eaves and past the arm of the crane, and no longer hangs still in the air after a bump.
- In the evening everybody in town finds a door.

Menus and HUD run on UI Toolkit and the Input System, with keyboard, mouse and controller, in the Hub and the other two games as well.

## Tests

Run on 31 December 2026 with Unity 6000.7.1f1:

| | Result |
|---|---|
| Game tests, in three parts at the same time | 1057 of 1062 passed, 4 failed, 1 skipped on purpose. One is the can under Known; the other three are in Clean The Flue and pass when they run by themselves. |
| Editor tests | 176 of 176 passed |
| The released package over the internet, two windows on one computer | Passed: playing together, and joining while the host still loads, 2 of 2 at the first try. About 33 to 50 ms there and back. |
| The build over the internet | Passed: cancelling while connecting and hosting again. On the build just before it: the golf course together, leaving and coming back, a second game. |
| The released package, treehouse | What was built and chosen is still there after quitting and starting again |
| The released package, playing alone | No connection to the internet in 132 seconds |

Not tested yet: two computers in two homes, losing the internet in the middle of a game, long online games and real controllers. Each player still earns clothes for themselves.

Known:

- Swinging down the street takes one press for every hold, and the holds are far apart.
- Grab a hold in the middle of a gulp and the can floats a few centimetres off the hand for a moment. Repaired in the next version.
- If the game crashes just after somebody was paid, those coins can be lost.
- At one hold by the treehouse railing the body cuts a little into the wood.
- The camera can lose sight of the orangutan for a moment behind the café awning and between the shelves of the marina shed.

## Coming next

- Hold one button to swing on from hold to hold, with strings of flags across the street and holds on the lamp posts.
- Leaves, road and walls with a little more depth.
- Coins to find in the town, and a backpack for coins and things.
- Landing with a roll, then missions, achievements and a few small unlocks.
- A trailer.
