# Orangutan Sandbox

First playable of the Orangutan Sandbox design document (v0.2): one block of a Pacific Northwest waterfront town, a mischievous orangutan and a golf cart. No way to lose, one optional job.

Open it from the hub, or with **Concept Games > Open Orangutan Sandbox**.

## Controls

| Input | Action |
|---|---|
| WASD, mouse | Move or steer, look |
| Space | The one traversal button: jump, grab, swing to the next hold, climb onto a roof, drop into the cart |
| Space held | Swings on from hold to hold in the direction of the stick, until it is let go. Settings > Controls > Hold to keep swinging: on, press on and press off, or off |
| C or Ctrl | Let go |
| E | Drive or leave the cart, pick up or put down, take something from someone or give it back. The cart comes before a prop, and the prompt always names what E will do |
| Left mouse | Throw, or use the leaf blower |
| Shift | Handbrake |
| R | Call the cart. During a stunt and for 20 s after it: try again from the start |
| B | Backpack |
| Esc, F3 | Pause, debug panel |

The hand is chosen automatically, and the free hand keeps carrying.

**Signature stunt:** drive east past the café, press Space beside the awning, swing over the rooftops, then drop from the teal boat hoist into the cart, which keeps rolling along the loop.

- **A result to beat:** the banner shows the holds and the time of this run next to the bests. A faster run or one with more holds is a best, and the banner says which. Bests are kept in PlayerPrefs (`StuntBests`), like the shared settings.
- **Timing pays off:** let go while swinging towards the next hold and the flight is fast; let go while swinging away from it and it is a slow, high lob.
- **Quick retry:** R puts the orangutan back in the cart by the café, facing down Main Street. A line at the bottom says so once an attempt has ended.
- **A clear finish:** near the landing the cart comes before the next hold, "Drop in" stays on offer for at least 0.8 s, and the empty cart slows down.
- **When it fails** one line says why: landed on the street or in the bay, or too few holds. An attempt starts with a leap towards a hold from a moving cart; any other jump says nothing.

**In this version:** the street, rooftops, boardwalk, hill track and treehouse, reacting townspeople with cameras to break and hats to snatch, thieving gulls, throwable props, the leaf blower and the Valet Service job.
**Left out, as the document says:** supermarket, skatepark, golf course and outfits.

## Camera and target marker

`ChaseCamera` never takes over from the mouse. Half a second after the mouse stops, it eases back:

- **In the air** it turns towards what Space would use next. In mid-flight it already turns towards the hold after the one being grabbed, so that one is in view when the hand closes.
- **Otherwise** it drifts behind the direction of travel.

It looks past one shoulder so the body does not cover the target, changes angle or shoulder when a wall is in the way, and opens from 60 to at most 68 degrees with speed. Posts and bars may pass in front of it; walls, roofs and awnings may not. It picks the angle by how much of the orangutan scenery hides, over the whole swing or, once that has died down, where it hangs (`HiddenWeight`). A beam or post in its way is passed by sliding round it (`GoRound`); after `GoRoundTime`, or `LostTime` without a view of the orangutan, it skips to the other side. When it has to step around scenery the move is spread over about a quarter of a second (`Glide`), and it avoids places where a sign or awning would fill the picture. On foot with something in hand it moves further to the side, so the body does not cover what you aim at.

`TargetHighlight` puts a white ring around the one hold Space would use, or around the cart. It shows faintly through scenery. No ring means Space only jumps, climbs or lets go, or that the ring would only be in the way (`OrangutanController.MarksTarget`): on foot with something in hand, and in a cart that is slow or already past the hold. Space still works then.

## How it is built

Everything is laid out in `OrangutanSandbox.unity` and set in the Inspector. `SandboxGame`, on the **Game** object, only gets the parts ready in the right order. All models, textures and sounds are made by the scripts in `Art/OrangutanSandbox`; nothing is third-party.

### Changing the map

| Below Game > World | What it is | To change it |
|---|---|---|
| Level | The scenery, an instance of `Level.fbx` | Reshape it in Blender |
| Grips | The holds, with a coloured dot each | Move, duplicate or delete. **Kind** says whether it is a bar, ledge, lamp post or branch |
| Props | Instances of the prefabs in `Prefabs/Props` | Move, duplicate, delete or drag in more. A prop belongs where it stands |
| Chains | The chain reactions, each with its props in order | Move the chain as a whole or its props one by one |
| People | Instances of the six prefabs in `Prefabs/People` | As with props. Two people closer than 3.2 m are friends: they nudge each other |
| CartLoop | The street the empty cart follows, drawn as a line | Move, add or delete points. Another place can bring its own **Loop Path**, for example in its prefab: the cart follows the one it was driving along. **Is Two Way** lets it go round both ways |
| Water | The bay. Height and speed of the waves, how long props float | In the Inspector. Colours and clarity are on `Materials/Water.mat` |
| PlayArea | The outline nobody can leave, drawn as a red fence | Move, add or delete the corners below **Outline** |
| Night | `TownNight`: who stays out at night. Below **Doors** where the others go (on the ground, arrow towards the door leaf), below **Roosts** where the gulls sleep (at the height of their feet) | Move, duplicate or delete doors and roosts, change the list |
| Life | Boat routes, gulls (`Prefabs/Gull`), smoking chimneys, salmon, the fountain | Move, resize, duplicate or delete the objects below it. At most four boats leave a wake |
| Places | Parking spot, landing of the stunt, places for the debug panel, quays where swimmers climb out | Move |

The orangutan and the cart start where they stand in the scene. Sky, haze and ambient light are in **Window > Rendering > Lighting > Environment**.

The game finds holds, props, people and chains by itself when it starts, so a copy works without further setup. **Concept Games > Orangutan Sandbox > Check The Scene** lists empty references.

### Changing values

All of these are assets in `Config`. Edit them in Play mode: most changes apply at once, and they are kept when Play mode ends.

| Asset | Values |
|---|---|
| `OrangutanTuning` | Running, jumping, reach, swinging, throwing, leaf blower |
| `GolfCartConfig` | Speed, steering, grip, righting itself, rolling on by itself, slowing down for the end of the stunt |
| `ChaseCameraConfig` | Mouse, distance, field of view, turning by itself, getting past scenery |
| `TownspersonConfig` | Senses, patience, walking speeds. `TownspersonConfigChatty` is for friends, who stay near each other |
| `Characters/<Name>` | How likely someone is to look, wave, step aside, nudge, clutch, take a selfie or film |
| `MischiefConfig` | Walking by, pictures, what knocks a camera away, fetching, snatching and the chase |
| `Belongings/<Type>` | Name in the prompt, how hard it must fall to break, when the owner has a new one |
| `GullConfig` | What scares gulls, how they fly, what they steal and how often; under **Night** how many sleep, when, and how shy they are then |
| `TownNightConfig` | How many people stay out at night, when the others leave and return, and what counts as being seen |
| `SandboxRules` | The job, the stunt with its finish and retry, and all their texts |
| `FeedbackConfig` | Sound, dust and shake per moment |
| `FxConfig` | How many, how big, how fast and what colour: every effect |
| `SoundLibrary` | Every sound with its volume, music and bay |
| `Props/<Type>` | How a type of prop behaves, and what flies off it in a hard knock. Its weight and colliders are on its prefab |
| `LookProfile` | Bloom and colour grading |

### From Blender to the scene

`SandboxModelImport` adds the collision to `Level.fbx` and joins the parts of the characters when Unity imports them. After an export with new empties, open the scene and choose **Concept Games > Orangutan Sandbox > Add New Markers From Blender**. It adds what is new and never moves anything, nor brings back what you deleted in the scene. Moving an old empty in Blender has no effect: move the object in the scene.

People, their belongings and props share one FBX file each, so their prefabs are copies of its parts. A changed shape comes through by itself; a new or moved part has to be changed in the prefab too.

Names in the Blender level:

| Name | Meaning |
|---|---|
| `GRAB_<name>` | A hold. `cornice` becomes a ledge, `lamp` a lamp post, `tree` and `cedar` a branch |
| `LOOP_nnn` | Path the empty cart follows. Copied to the scene once |
| `TRAIL_nnn` | Track to the treehouse (used by the tests) |
| `PROP_<Type>_nnn`, `NPC_<Type>_nnn` | Where a prefab with that name goes |
| `MARK_<name>` | Start positions, parking spot, treehouse. Copied to the scene once |

Meshes starting with `NC_` have no collision; `COL_` meshes are collision only. In `Level`, `Golf` and `Town` a drawn mesh with a `COL_` twin of the same name leaves the collision to that twin. Some prefixes do more:

| Mesh | Meaning |
|---|---|
| `NC_Far...`, `NC_Grass...` | Background and ground cover: no shadow |
| `NC_Boat_...`, `NC_Float_...` | Bobs on the waves where it lies |
| `NC_Craft_...` | Sails along a `BoatRoute` in the scene |
| `NC_Pool...` | Surface of a pond or basin. Give a new one the Water material in the scene |
| `LIB_...` | Part of a prefab, such as the salmon. Hidden in the block. `LIB_Gull...` is the old gull and no longer used |

`EDGE_nnn` and `MARK_smoke_n` were copied to the scene once, to **PlayArea** and **Life**.

Blender X is Unity X, and Blender Y is Unity Z.

### The world around the town

`osb_level.py` makes the pieces you play on; `osb_world.py` makes everything around and between them.

- **Land:** `land(x, y)` gives the height everywhere, from the hills to the bottom of the bay. One grid makes both the solid near part (`Terrain`) and the background (`NC_FarLand`), so there is no seam.
- **Edge:** `PlayArea` puts an unseen wall on its outline, on layer 11, which the camera and the aim ignore. Always give it a visible reason: the fences, quay and thickets from `edge()` stand on the same line (`EDGE` in `osb_world.py`). Anyone who gets past is put back on the road.
- **Life:** has no effect on play.
- **Who makes what:** plants, stones, clouds and the far land are in `osb_nature.py`, boats and quay in `osb_marina.py`, the treehouse and its trees in `osb_treehouse.py`, the golf course in `osb_golf.py`, homes, square and street furniture in `osb_town.py`. The golf course and the single town pieces have their own files, `Golf.fbx` and `Town.fbx`, and stand in the scene as prefabs (`Prefabs/Golf`, `Prefabs/Town`).
- **Climbing:** what you see is what you hold. Stones and trunks have a simple collision of the same shape (`COL_Stones`, `COL_ShoreRocks`, `COL_Trunks`, `COL_HoldTrunks`); leaves have none.
- **Lost and Found:** each lost object is a `FindDefinition` in `Config/Finds` with its prefab in `Prefabs/Finds`. They stand in the scene under **LostAndFound**, named by place ID. **Check The Scene** reports one that floats, is sunk in, cannot be seen from close by or has no place ID of its own; `FindReachTests` climbs to each of them. Picking them up is not made yet.

### Water

`Water.shader` draws rolling waves, a view down to the sand, reflections of what is on screen, foam, rings and wakes. `WaterSurface` sends it the waves and uses the same ones for `Height(x, z)`, so boats and props sit on the water you see.

- `Ring` makes rings where something falls in, `Wake` a trail behind a boat.
- Props that fall in float for a while, then go home.
- `osb_water.png` is data, not a picture: slope, height and foam. Keep **sRGB** off in its import settings.
- The camera needs **Depth Texture** and **Opaque Texture** on; they are set on the camera in the scene.
- `BaySheet.asset` is the flat grid. **Concept Games > Orangutan Sandbox > Rebuild The Sheet Of Water** makes it again after a change in `WaterSheet`.

### Feedback

`SandboxFeedback` gives six moments one body reaction, one sound with a slightly random pitch, and one burst of dust or camera shake:

| Moment | Body | Sound | Visual |
|---|---|---|---|
| Grab | Arm stretches to the hold, body trails behind the hand | `grab_metal`, `grab_leaf` | Dust or leaves |
| Release | Stretches out, chest first | `release`, `whoosh_big` when well timed | Dust off the hold |
| Land in cart | Squashes into the seat, arms up | `cart_land` | Ring of dust |
| Hard landing | Slaps the ground, or rolls after a very big fall | `land_hard` | Ring of dust |
| Missed grab | Paddles at thin air and looks at the player | `grab_miss` | Dust at the hand |
| Cart impact | Thrown towards the obstacle | `crash` | Shake; dust if the cart is empty or screen shake is off |

Each part can be switched off in the debug panel (F3); clicking a name switches the whole row. Switches reset when the scene reloads. The controller only reports moments and never waits for a reaction. Body reactions are drawn in `OrangutanPose` and do not move the physics body.

### Effects

All particles are drawn by four VFX graphs in `Vfx`. `Prefabs/Fx` holds one of each, and `SandboxFx` sends them events: what, where, how many. Nothing is created or thrown away while playing.

| Graph | Events | Used for |
|---|---|---|
| `Clouds` | `Dust`, `Smoke`, `Mist`, `Foam` | Grabs, landings, tyres and the leaf blower; chimneys; spray over a splash; fire extinguisher |
| `Debris` | `Grit`, `Chip`, `Crumb`, `Leaf`, `Sprig`, `Feather` | Stones in dust, wood, food, branches, gulls |
| `Water` | `Splash`, `Drop` | The crown of water and loose drops: bay, salmon, fountain, spilled coffee, hose |
| `Light` | `Spark`, `Glint`, `Gust` | Broken phones and cameras, camera flash, air out of the leaf blower |

- **Amounts and colours** are in `Config/FxConfig`. **How something moves, fades and is lit** is in the graph: double-click it. Play a scene next to it, and changes show at once.
- **Clouds and splashes** are flipbooks with six baked light directions (`osb_fx_puff_p/_n`, `osb_fx_splash_p/_n`), so they follow the sun, lamps and night. These pictures are data: keep **sRGB** off.
- **Stones, chips, crumbs, leaves and feathers** are lit meshes from `FxShapes.fbx`. They bounce off what the camera sees, so one that falls behind something can drop through the ground there.
- **Sort** is off on every output. With it on, see-through particles were not drawn at all in our tests (Unity 6000.5.2, VFX Graph 17.5).
- **A new effect:** copy a system in one of the graphs, give it a new event name, and add a method to `SandboxFx`. Every system reads `position`, `velocity`, `size`, `color`, `alpha`, `spread` (how fast a burst flies apart, m/s) and `spawnCount`. `Drop` and `Mist` also read `floorY`, the height of the water: drops vanish there, spray stays above it.
- **Ready for tools that are not in the game yet:** `SandboxFx.Extinguish`, `Hose` and `Saw`. Nothing calls them.
- **Weaker devices:** VFX Graph needs compute shaders and storage buffers. PC and consoles have them; WebGL 2, OpenGL ES and old phones do not, and there none of the particles show. The game itself goes on: sounds, camera shake, the light of a camera flash and the rings on the water do not depend on the graphs. A version for such devices needs a replacement for these, most important first: the splash (`Splash`, `Drop`), dust at grabs and landings (`Dust`), air out of the leaf blower (`Gust`), the star of a camera flash (`Glint`), then the rest, which is decoration.
- **Two players:** effects follow what each game already sees. Nothing about them is sent, so single particles differ between the two screens.
- **Cost:** with everything going off in one view, drawing takes 0.6 ms longer at 15:00 and 0.9 ms at 23:00 (RTX 5080, in the Editor). The sphere particles before this took 31 and 26 ms. `FxCostTests` measures it.
- **Pictures in tests:** VFX graphs only move while a camera draws. A test that draws only for its picture shows no particles; let the camera draw every frame, as `FxPictureTests` does.
- `FxPictureTests` plays every effect in the town and saves pictures when `OSB_SHOTS` is set.

### Hanging poses

`OrangutanPose` picks one of four ways to hang for every hold when the leap starts: one arm, both hands, knees tucked or legs splayed. Ledges and rails never get the splayed one, and lamps and branches are never taken with both hands; at low speed bars are not splayed either. The same way never comes twice in a row. When a big swing carries the body over the hold it is drawn crouching on top, because following the arm would stand it on its head. All of this is looks only.

### What he does by himself

`OrangutanPose.Life.cs` makes the orangutan look awake. It is looks only: nothing changes the game, and any input ends it at once.

- **Waiting:** after a few seconds he scratches his head or ribs, looks out over the town, stretches, sniffs the ground or shakes his fur; after a longer wait he sits down. Never the same twice in a row. On slopes and close to walls he only does what works on all fours.
- **Noticing:** while the player leaves the camera alone, his head follows people, gulls, fruit and the other orangutan. He waves at who is near, laughs when somebody falls over and bats at a gull that flies up. With fruit in his hand he nibbles at it when he stands still; it is never used up.
- **Moving:** jumps without a hold in reach are long, tucked or wide, and a fast release can become a somersault. With a hold in reach he always stretches out for it, so the player can see that. Landings lean a little to one side, and after a hard one he shakes himself. When he hangs still he dangles his legs.

Everything can be set in `Config/MotionConfig.asset` under *Life*. `Idle Moves` holds how long each move takes and how often it is chosen; a chance of 0 means only as a reaction.

### Look and light

- **Shaders by name:** `SandboxModelImport` picks the shader from the Blender material name.

  | Name begins or ends with | Shader | Remarks |
  |---|---|---|
  | `leaf`, `pine`, `vine`, `needle`, `fern`, `moss`, `hydrangea`, `flower` | `Foliage` | Light comes through; sways only where Blender marked it (`shade`: red is how open to the sky, green how loose). Exactly `leaf` and `leaf_deep` are plain paint |
  | `mountain`, `snow`, `far_`, `cloud` | `Backdrop` | Takes only part of the haze |
  | ends with `_beam` | `LightBeam` | Turning beam of the lighthouse, dark until its lamp group is on |

- **Lamps:** a material whose name ends with `_glow` belongs in a **Lamp Group** in `Config`, or it looks the same day and night.
- **Fur:** `leaf()` in `osb_core.py` is one large pointed tuft. `fur()` in `osb_actors.py` lays them in overlapping rows. Keep them few and big, so the outline shows separate points.
- **Light:** the sun is the **Sun** object. Its direction must match `SUN_PITCH, SUN_YAW` in `osb_core.py`, which place the glow in the painted sky.
- **Shared settings:** while the scene is open, `SandboxLight` raises the shadow and anti-aliasing quality of `ConceptURP`, then puts it back. The camera also uses that asset's second renderer, `ConceptURP_Outdoor_Renderer`, which adds ambient occlusion.
- **Reference shot:** `ReferenceShotTests` hangs the orangutan from the café awning at the angle of the document's gameplay image. Set `OSB_SHOTS` and compare its `reference.png` after changing the art.

### Swing tuning

All jump, grab and swing values are in `Config/OrangutanTuning`.

- A grab keeps only the speed that is square to the arm. Below **Keep At Least**, **Return Share** of the loss comes back along the swing, never more than **Max Return**.
- **Perpendicular Weight** makes Space prefer holds where the arm would meet the flight squarely.
- **Reach Speed**, **Reach Speed Timed** and **Reach Speed Backswing** set the pace of a flight after a release at a standstill, towards the next hold and away from it. **Timed Release Speed** and **Backswing Speed** are the swing speeds at which a release counts fully as one or the other.
- With the button held, **Swing On Speed** is the top speed on a hold and **Swing On Boost** how much of a well-timed release it gets; both are lower than for short presses, so own timing stays the fastest. **Swing On Past** is how far the body goes past the hold first. `OrangutanController.KeepMoving` says that the button is held and `OrangutanController.SwingOn` what that means on a hold; another way of moving can read the same `KeepsMoving`.
- A fast flight rises as high as one at **Arc Speed Timed**, so it does not clip the roofs. A slow one is higher, up to **Longest Flight**.
- F3 shows the speed before and after the last grab, what was given back, and the average kept.

### Rebuilding the models

Open `Art/OrangutanSandbox/OrangutanSandbox.blend`, then run in Blender's Python console, with the path to your checkout:

```python
import sys; sys.path.insert(0, r"<repo>\Art\OrangutanSandbox")
import osb_actors, osb_level
osb_actors.build(); osb_level.build()
```

The people, their belongings and the gull have their own script and need no .blend. It writes `People.fbx`, `Gull.fbx` and their colours, `osb_people.png`:

```powershell
blender -b --factory-startup --python Art/OrangutanSandbox/osb_people.py
```

The effects have two scripts: `osb_fx.py` writes the small shapes in `FxShapes.fbx`, `osb_fx_textures.py` bakes the flipbooks (about two minutes, needs only the Python that comes with Blender):

```powershell
blender -b --factory-startup --python Art/OrangutanSandbox/osb_fx.py
```

`osb_golf`, `osb_town`, `osb_finds` and `osb_street` build their own file the same way. Set `OSB_MODELS` to a folder to export there instead of into the project.

The scripts replace the objects in their collections, so put lasting changes in the scripts. Materials are reused: delete one from the .blend before rebuilding if you changed its colour in `osb_core.py`.

## Townspeople

Every `Townsperson` has limited sight and hearing: Idle > Notice > React > Recover. That script is the brain. `TownspersonRemarks` picks what they do when you walk by, `TownspersonPhotos` takes pictures, `TownspersonThings` looks after what they carry and `TownspersonPose` draws it all.

- They see 10 m ahead, 60 degrees to either side of where the head points, and never up at the roofs. A run carries 2.8 m, a crash up to 14 m.
- Each reaction is one pose, one turn of the head and one sound (`folk_*.wav`).
- **Walking by:** they look, wave, step aside, nudge a friend, hug their coffee or bag, or take a selfie with you behind them. The character asset and what you are doing decide which; never the same one twice in a row. Stand still and they film you. Whoever sees a stunt landing applauds.
- **Cameras:** the red light blinks fast just before the flash. Any thrown prop, the leaf blower, a fright, or a landing or swing right next to them knocks it out of their hands, and it breaks where it falls. They fetch it, look at the cracks and complain. After 25 s they have a new one.
- **Snatching:** E next to someone takes what they hold up, else what they hold or wear. They run after you for up to 7 m. Put it down and they fetch it; hold it out with E and they thank you. Cart, holds and nearer props come first.
- What they own is a `Belonging`: a prop that hangs on an empty in the person's prefab. Move that empty to change how it is worn. Lost, sunk or eaten, it always comes back.
- Each prop has one caretaker: whoever lives nearest, up to 13 m away. They put moved props back once these have come to rest. Chain-reaction props have none; only the debug menu resets those.
- F3 has "Go to the next townsperson", and shows what the nearest one is doing and how aware of you they are.

**At night** (`DayClock.IsNight`, about 19:45 to 6:06) most of them go home. `TownNight` decides who and when, `Townsperson` only walks, goes in and comes out.

- Eight of the 22 stay out (`Stay Out` in `TownNightConfig`), first the ones listed on **World > Night**. They notice, film, and lose cameras and hats as by day.
- The others walk to the nearest door and wait there until nobody can see them. Out in the street they are only gone after three unseen seconds and with no orangutan within 20 m. `PlayerSight` tells whether something is in view of any player's camera.
- Nobody leaves without everything they own, or while something in their corner is out of place. Keep someone's hat and they stay up.
- What gets moved in the corner of somebody who is indoors goes back by itself, once nobody sees it.
- In the morning they step out unseen, at their own spot or at the door, with whatever was broken or eaten replaced.
- Someone indoors has `IsAway` set and is switched off, but stays in `Level.People`. Check `IsAway` in anything that goes through that list.
- **Two players:** the host decides who goes home, for both cameras. The guest's window reports its camera to it (`CameraReport`, ten times a second while it moves). Without news for 1.5 s, everything in a clear line from the guest's orangutan counts as seen. The guest's window waits too: whoever is in its picture stays until the guest looks away (`CoopNight`). When the host leaves, the guest's town goes on with whoever is indoors and asleep at that moment.

## Gulls

Perched gulls sit where they stand in the scene. Run at them, drive past or throw something and they burst up together, fly rounds and land on the same spot.

- Food that you carried off and left in the open, 2.6 m or more from you, is stolen after a few seconds. Now and then one takes a snack out of someone's hand.
- Hit or scare the thief and it drops its loot. Eaten food is back on its table.
- **At night** four in five fly to a roost, tuck their head in and sleep: no thefts, no rounds, no cries. Walk up to within 2 m, run or drive past, or throw something close, and they burst up, circle for a few seconds, and go back to sleep on the same roost. In the morning they return to where they live.
- A `GullRoost` (below **World > Night > Roosts**) is where the feet go: dock posts, bollards, lamps, parapets, ridges. One gull per roost; with fewer roosts, fewer sleep. The guest of a shared town is told the number of the roost in the order of the scene, so both players need the same scene.
- Which props are food is a tick box on `Props/<Type>`. `GullFlock` decides who flees and who steals; `Gull` flies.

## Chain reactions

Three arrangements of ordinary props on Main Street, below **World > Chains** in the scene. To make another, add an object with a `StreetChain` there and put props below it. Nothing is scripted once one starts, so no two runs are the same.

| Chain | Where | Start | Then |
|---|---|---|---|
| Cart | Boathouse | Clip the bin at the edge of the pavement | Bin > sign > chair, usually also table, second chair and banana |
| Throw | Bakery | Throw the cone, or anything else, at the crate stack from the west side | Crates > sign > apples, usually into the road |
| Blower | Book shop | Blow at the umbrella from the west side | Umbrella > boxes > bucket or cone |

- F3 has "Reset cart chain", "Reset throw chain" and "Reset blower chain".
- Each prop type has its own knock, `hit_<type>.wav`.
- Props go to sleep once they have all but stopped (`PropItem.Settle`).
- The gaps between props matter. Run `StreetChainTests` after moving one; it logs a `[Chain]` line per run.

## Backpack

B on the keyboard, View on the controller, or Pause > **Backpack**. Alone the clock stops. The coins stand on top of every page; the shoulder buttons, Tab or a click turn the pages.

| Page | Shows | Where it comes from |
|---|---|---|
| Items | What is in the hand and on the own tool rack | `BackpackContents` |
| Clothes | What is worn and can be worn | `WardrobeScreen` |
| Collection | Found, owned and built, x of y, and the best stunts. What is missing is an outline | `CollectionBook` |

- **Something new to carry:** its `PropDefinition` needs an **Id** (`prop.toolbox`, never change it later), a **Display Name**, one line of **Use** and an **Icon**. "Check The Scene" says what is missing.
- **Another place for things**, such as pockets later: a few lines in `BackpackContents.Find`. The page shows whatever it finds. Nothing about it is in the save yet.
- **Another group to collect:** a few lines in `CollectionBook.Read`. It counts from the save and the catalogs and keeps no numbers of its own.

## Things to wear

The page **Clothes** of the [backpack](#backpack) shows the orangutan beside five tabs: Head, Eyes, Body, Back and Feet. Each tab lists None and what the player owns. Moving to a tile tries it on, **Equip** keeps it. Nothing that is worn changes how the orangutan moves.

| Item | Tab | How to get it |
|---|---|---|
| Sunglasses | Eyes | There from the start. Choose None to take them off |
| Harbor Cap | Head | Lies on the crate by the marina shed |
| Straw Hat | Head | On the scarecrow in the garden behind the shops |
| Hard Hat | Head | At the free end of the marina crane's arm |
| Reading Glasses | Eyes | On a stack of books on the roof of the bookshop |
| Swim Goggles | Eyes | On the towel at the end of the pier |
| Fairway Visor | Head | Drive one full lap in the cart, then park by the red flag near the start |
| Market Apron | Body | Put three apples or bananas in the basket on the pavement in front of the chandlery (the shop with the ship's wheel) |
| Trail Pack | Back | Bring the red toolbox from the roof of the Outfitter to the bench at the treehouse |
| Blue Sneakers | Feet | Land the signature stunt |

Nine more outfits are sold in the [shops](#shops).

- **Where it is set up:** items are `CosmeticDefinition` assets in `Config/Cosmetics`, listed in `CosmeticCatalog` with the tabs and the starters. The places are prefabs in `Prefabs/Cosmetics`, laid out below `WearSpots` in the scene. Move them there.
- **A new item to find:** make a definition, add it at the end of the catalog, and place a `CosmeticPickup`. No code.
- **A new item to earn:** place a `DeliveryObjective`, `LapObjective` or `StuntObjective` and set its item, text and amounts in the Inspector. Another kind of job is a small class that derives from `CosmeticObjective`.
- **On the body:** `CosmeticWearer` puts pieces on the sockets of `Orangutan.prefab` (head, chest, pelvis, both feet). The sunglasses are the part `HeadGlasses` of the model itself, so an orangutan that is told nothing wears them.
- **Wide brims:** a hat with **Has Wide Brim**, such as the straw hat, keeps the orangutan from holding a hand above its eyes, which would go through the brim.
- **Hats and the neck:** on all fours and over an edge the head tips far back, into the neck and the pack. **Pushed Up** on the hat is how many degrees its back then goes up, about the front edge; the angles it starts and ends at are on `CosmeticWearer`. Keep it small (8), or the bare head shows. In the model a hat needs a lining: faces between two `len(b.f)` and `b.lining(first)`. `WearableClimbTests` measures all of it.
- **In the cart:** an item with **Is Hidden In Cart**, such as the pack, is put away while driving, because the seat would go through it. The backpack still shows it.
- **Saving:** found, earned and worn items are saved at once, for each player separately. Saving tries again for a moment when something else holds the file. A job half done starts again when the scene reloads.
- **Models:** `osb_wear.py` builds the clothes, the places and the wardrobe pictures. Each one is a model file of its own. The clothes are fitted to the coat with rays, so run `actors wear` after changing the body.
- **Debug panel (F3):** "Go to the next thing to wear" and "Own everything to wear". The second one is saved in your own profile.

Tests use a save of their own (`TestProfiles`), so yours is never touched. `WearablesTests` takes or earns every item where it is. The project check reports an item that has no model, no tab or no place in the town. With `OSB_SHOTS` set, `WearablePictureTests` writes pictures of the outfits.

## Shops

The Café, Books, Outfitter, Bakery, Boathouse and the supermarket are open. The door of a street shop swings open for whoever comes near. Press Interact at the counter to buy or sell. Alone the game pauses meanwhile, in co-op it goes on.

**Coins** come from play only: a signature stunt pays 30, a job for something to wear 40, giving a belonging back 4 (the same person pays again after two minutes). They are saved with the owned items, for each player separately. There is no real money in it.

| Shop | Outfits (coins) | Goods (coins) | Buys what you carry (pays) |
|---|---|---|---|
| Outfitter | Knit Beanie 30, Striped Scarf 40, Top Hat 90, Hero Cape 120, Gold Crown 300 | | Hat 8, handbag 14, parasol 10 |
| Café | Bow Tie 25 | Coffee 8 | Coffee, donut or ice cream 3, apple or banana 2 |
| Books | Heart Glasses 35 | Book 20 | Book 8, camera 12, phone 10 |
| Bakery | Chef Hat 45 | Donut 7, bread 10 | Bread 4, donut 3, apple or banana 2, crate 6 |
| Boathouse | Rain Boots 60 | Bucket 15, life ring 45 | Bucket 5, life ring 18, crate 5, box 4, cone 4 |
| Market (supermarket) | | Apple, green apple, orange or banana 3, bread 10 | Any of the four fruits 1, bread 4 |

- **Hidden and earned items are never for sale**, and only an outfit from a shop can be sold again, for half its price. `ShopTests` checks the first.
- **Where it is set up:** one `ShopDefinition` per shop in `Config/Shops` holds the goods, prices and what it buys. `CoinRules` holds what play pays. No code needed for a new price or a new good.
- **Goods on the counter** are real things in the town (`Prefabs/Shops/<Name>Stock`), listed on the `ShopCounter`. They cannot be picked up until they are paid for, and a sold thing goes back to its own place after a while. A shop never sells for less than any shop pays.
- **The red toolbox is not bought anywhere**, because the Trail Pack job needs it.
- **Doors:** `ShopDoor` is solid only while it is shut and nobody is near. That keeps the camera in the room without ever pushing anybody.
- **The supermarket** has its counter, shopkeeper and goods inside `Supermarket.prefab` under `Tills`, at the checkout nearest to the doors. It pays less for fruit than the Bakery, because fruit lies about in it for free.
- **Models:** `osb_shopwear.py` (outfits and goods), `osb_shopicons.py` (pictures of things to trade), `osb_shop_rooms.py` (collision of the four row houses), `osb_shops.py` and `osb_cafe.py` (what you see).

## Graphics quality

**Settings > Display** has three levels, set in **Project Settings > Quality**. Each has a pipeline asset of its own in `Assets/Shared`:

| | Low | Medium | High |
|---|---|---|---|
| Pipeline | `ConceptURP_Low` | `ConceptURP_Medium` | `ConceptURP` |
| Shadows | 35 m, 1 cascade, 2048 | 60 m, 2 cascades, 2048 | 80 m, 4 cascades, 4096 (from `SandboxLight`) |
| Anti-aliasing | off | 2x | 4x |
| Render scale | 0.8, FSR | 1 | 1 |
| Ambient occlusion | off | on | on |
| LOD bias | 1 | 1.5 | 2 |

High is the look everything is made for. The first start guesses a level from the graphics card (`FirstQuality`); after that the player's choice counts. `QualityViewTests` takes a picture of the street at each level and measures it.

## Detail levels

Small and far things are left out, so that a wide view costs about half (street 7200 to 4150 draws, at 20:00 8450 to 4030).

- **Shared prefabs** (props, belongings, finds, places for wearables, people, gulls, planters, benches, bollards) have a **LODGroup** on their root. The last number in it is the part of the picture height below which the thing is gone, times the LOD bias (2 at High, 1.5 at Medium, 1 at Low; never set it below 1, or small things vanish in front of you). Give a new small prefab one too: 0.009 for a loose thing, 0.004 for food and belongings, 0.008 for finds and people. Fade Mode is Cross Fade with Animate Cross-fading. People lose their faces and gulls their legs a step earlier.
- **Shadows of small things** end nearer than the rest: `SandboxLight`, by layer. Drawn parts of small scenery without a collider are on the layer **Detail** for this.
- **Ambient occlusion** is set in `Config/LookProfile`, no longer in the renderer asset (Unity 6.7 ignores the values there). After Opaque with source Depth saves drawing the whole town once more; Before Opaque or Depth Normals brings that back. It also darkens what glows, so `GlowMaterial` draws lit lamps just after it; a new lamp only needs its lamp group.
- **GPU Resident Drawer is off** on purpose: it made 29 % fewer draws but no frame shorter (our plant and water shaders do not support it), and it needs Forward+ for every game here and Keep All for the BatchRendererGroup variants.
- `DetailLevelTests` measures the three wide views, compares every metre of a walk along the street with a picture where nothing is left out, and checks from how far gulls, people and props are seen.

## Tests

**Window > General > Test Runner > PlayMode** has play-throughs of the stunt, the climb, the cart loop, the hill track, the job, props and people, and the hub button. Set the `OSB_SHOTS` environment variable to a folder to save screenshots.

`SandboxCameraTests` plays the stunt holding only W and tapping Space, and hangs from every hold facing four ways. With `OSB_SHOTS` set it also writes `camera_run.txt` and `camera_survey.txt`, which list where the target is off screen or hidden. `camera_run.txt` ends with the largest camera jolt. The same class plays the spots where scenery is in the way, and fails when the camera jumps or the orangutan stays hidden too long: the rooftop pergola and the second cafe balcony (`cover_*.txt`), 48 drops from the hoist (`drops_*.txt`) and a sweep of leaps from the driving cart to the awnings (`leaps.txt`).

`StuntLoopTests` covers the results, the timing, the retry, the finish, the reasons for failing and the E key. It logs a `[Timing]` line: a player who lets go at the best moment against one who does so at the worst, both for one who uses the first pass of a swing and one who waits for the next. `TestBests` gives every test run its own bests, so yours are never touched.

`SwingPoseTests` checks that the body is never drawn upside down, that the hand stays on the hold and that the ways to hang vary. With `OSB_SHOTS` it saves side views (`pose_<way>_<nn>.png`).

`PoseClearanceTests` measures how far the arms go into the head on a wall, how far the legs go into a bench he vaults, and whether he really sits on the ground. Each case logs a `[Clear]` line. The numbers to tune are in `Config/ClimbPoseConfig.asset` under *Head and arms on a wall* and in `Config/MotionConfig.asset` under *Life*.

`CartDrivingTests` measures the cart: run-up to the café, lap time, kerbs, walls, righting and what the empty cart does during the stunt. Each run logs a `[Cart]` line. The numbers to tune are in `GolfCartConfig`.

`MischiefTests` covers walking by, cameras, snatching and giving back; `GullTests` covers the gulls. Both save pictures with `OSB_SHOTS`.

`NightGullTests` and `NightPeopleTests` cover the night: falling asleep, a woken gull, going home and coming back out of view, and the morning. The view is measured apart from `PlayerSight`. `CoopNightTests` and `CameraReportTests` cover the same with two players. For two real windows, `CoopNightSteps` lists the test steps: they write down who goes home or comes out and whether that window showed it.

`WorldTests` tries to get the orangutan and the cart past the edge at many places, and checks that the water moves, boats ride it and props float.

`SceneSetupTests` checks that no reference in the scene is empty and that copied holds and props are picked up.
