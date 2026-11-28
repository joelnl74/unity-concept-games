# Clean The Flue: Rooftops

A first-person spin-off of [Clean The Flue](../CleanTheFlue/README.md). You walk the roofs of a six-house terrace at night, sweep each chimney from the top, dig out what people lost down the flues, and then automate the work with rotary machines and a **soot line** that carries bags of soot down the roof to the merchant's cart.

## The loop

1. **Sweep.** Walk up the roof to a chimney, jump onto the stack and look down. Hold the left mouse button to scrub soot inside your rods' reach. Loose soot breaks fast. Caked soot and tar crust lower down take longer and are worth more.
2. **Haul.** Soot goes into your sack. When it's full, walk back to the scaffold and press E at the hopper to sell it.
3. **Upgrade.** Press Tab for nine upgrades: brush size, bristles, extension rods (reach deeper), sack size, merchant price, the draught gauge, boots, rotary machines and the soot line.
4. **Find things.** Each flue hides two lost items (12 in all, from a tin soldier to Grandma's ring). They glint once the soot above them is gone, and you click to grab them. The draught gauge ticks faster as your brush gets close.
5. **Take contracts.** The other five chimneys are boarded up. Press E on a stack to buy its contract. Deeper flues pay more per unit of soot.
6. **Automate.** See below.

A chimney counts as swept at 90% clean. That pays a bonus and lights the fire, so smoke rises from the stack. **Win:** all six chimneys swept. You can keep playing afterwards.

## Automation: machines and the soot line

**Rotary machines.** After buying one, press E on a chimney stack to bolt it on. It lowers a spinning brush down the flue and digs from the top, putting the soot into its own bin. The lamp on the machine is green while it digs, amber when idle and red when its bin is full and it has stalled. Press E on the machine to empty the bin into your sack. When the flue is clean, press E to pick the machine up and move it to the next stack.

**The soot line** (needs the Soot line licence) is what turns machines into real automation:

- Every machine has a **spout** on the street side of its stack. When the bin holds a bag's worth of soot (20 units), the machine drops a bag onto the roof cell under the spout, but only if a piece of line is there.
- Press **B** for build mode. The front roof slope becomes a grid of 0.5 m cells. Blue plates mark machine spouts. Green plates mark the stretch of gutter directly above a merchant's cart.
- **Chutes** ($12) carry bags down the slope or sideways along the roof. They never carry bags uphill. Hold the left mouse button and drag to lay a line: each chute turns to point at the next one. Press R to rotate, and left-click an existing chute to re-aim it.
- **Downpipes** ($150) go in the gutter (the bottom row). A bag that reaches a downpipe drops down the pipe. If the merchant's cart is below, the bag is sold on the spot. If not, it bursts on the pavement.
- Bags queue behind each other. Two chutes pointing at each other jam. A chute that leads nowhere tips its bags off the roof. The HUD counts bags shipped, lost, moving and jammed.
- Right-click a piece to remove it for a full refund.
- Level 2 of the licence greases the chutes so bags move twice as fast. Level 3 brings a second merchant cart outside No. 9, so lines from the far chimneys can be much shorter.

The puzzle is routing. Each machine needs a line from its spout down to a gutter over a cart, and lines from neighbouring chimneys can merge into one gutter run. The cart sits in front of No. 1, so the far chimneys need long gutters (or the second cart).

## Controls

| Input | Action |
|---|---|
| WASD, mouse | Move and look |
| Space / Shift | Jump / run |
| Hold LMB | Sweep soot |
| Click | Grab a find |
| E | Sell at the hopper, take a contract, install / empty / pick up a machine |
| Tab | Upgrades |
| B | Build mode for the soot line (1 chute, 2 downpipe, R rotate, RMB remove, drag to lay a line) |
| F | Headlamp |
| Esc | Leave build mode or the shop, otherwise pause |
| F3 | Debug panel (coins, unlock all, install a machine, auto-route a line, win) |

If you fall off the roof you're put back on the scaffold, and a quarter of your sack is spilled.

## Code

All scripts are in `Assets/Games/Rooftops/Scripts` (assembly `ConceptGames.Rooftops`). The scene `Rooftops.unity` holds one `Game` object with `RooftopsGame`. Everything else is built in code and reuses Clean The Flue's textures, sounds and helpers.

| File | What it does |
|---|---|
| `RooftopsGame.cs` | Root: `IConceptGame`, game flow, selling, contracts, machines, finds, swept bonuses, debug commands |
| `RoofWorld.cs` | Street, houses, roof slabs, chimney stacks and flues, scaffold and hopper, merchant carts; `RoofGeo` holds the roof geometry |
| `Chimney.cs` | One flue's soot grid (tiers, digging, finds, exposure) |
| `FindItem.cs` | The twelve lost items |
| `SootLine.cs` | The roof grid, chutes and downpipes, bag simulation, the build-mode ghost and overlay |
| `RotaryMachine.cs` | The machine: digging, bin, spout and status lamp |
| `PlayerTool.cs` | Crosshair actions: sweeping, interactions, build mode, draught gauge |
| `FirstPersonController.cs` | Walking, looking and the headlamp |
| `RoofEconomy.cs` | Upgrades (costs, values, prerequisites), coins and the sack |
| `RooftopsUI.cs` | HUD, upgrade shop, title and win panels, coin popups |
| `RoofFX.cs` | Soot, puff and sparkle particles |

Tune upgrade costs and values in `RoofUpgrades.Defs`. Chimney depths, contract prices and value multipliers are at the top of `RoofWorld`. Piece costs and the bag size are constants at the top of `SootLine`.
