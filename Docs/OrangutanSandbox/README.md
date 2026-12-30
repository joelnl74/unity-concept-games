# Orangutan Sandbox

First playable of the Orangutan Sandbox design document (v0.2): one block of a Pacific Northwest waterfront town, a mischievous orangutan and a golf cart. No way to lose, one optional job.

Open it from the hub, or with **Concept Games > Open Orangutan Sandbox**.

## Controls

| Input | Action |
|---|---|
| WASD, mouse | Move or steer, look |
| Space | The one traversal button: jump, grab, swing to the next hold, climb onto a roof, drop into the cart |
| C or Ctrl | Let go |
| E | Drive or leave the cart, pick up or put down, take something from someone or give it back. The cart comes before a prop, and the prompt always names what E will do |
| Left mouse | Throw, or use the leaf blower |
| Shift | Handbrake |
| R | Call the cart. During a stunt and for 20 s after it: try again from the start |
| Esc, F3 | Pause, debug panel |

The hand is chosen automatically, and the free hand keeps carrying.

**Signature stunt:** drive east past the café, press Space beside the awning, swing over the rooftops, then drop from the yellow boat hoist into the cart, which keeps rolling along the loop.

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

It looks past one shoulder so the body does not cover the target, changes angle or shoulder when a wall is in the way, and opens from 60 to at most 68 degrees with speed. Posts and bars may pass in front of it; walls, roofs and awnings may not. When it has to step around scenery the move is spread over about a quarter of a second (`Glide`), and it avoids places where a sign or awning would fill the picture. On foot with something in hand it moves further to the side, so the body does not cover what you aim at.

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
| CartLoop | The path of the empty cart, drawn as a line | Move, add or delete points |
| Water | The bay. Height and speed of the waves, how long props float | In the Inspector. Colours and clarity are on `Materials/Water.mat` |
| PlayArea | The outline nobody can leave, drawn as a red fence | Move, add or delete the corners below **Outline** |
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
| `ChaseCameraConfig` | Mouse, distance, field of view, turning by itself |
| `TownspersonConfig` | Senses, patience, walking speeds. `TownspersonConfigChatty` is for friends, who stay near each other |
| `Characters/<Name>` | How likely someone is to look, wave, step aside, nudge, clutch, take a selfie or film |
| `MischiefConfig` | Walking by, pictures, what knocks a camera away, fetching, snatching and the chase |
| `Belongings/<Type>` | Name in the prompt, how hard it must fall to break, when the owner has a new one |
| `GullConfig` | What scares gulls, how they fly, what they steal and how often |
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

Meshes starting with `NC_` have no collision; `COL_` meshes are collision only. Some prefixes do more:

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
- **A new effect:** copy a system in one of the graphs, give it a new event name, and add a method to `SandboxFx`. Every system reads `position`, `velocity`, `size`, `color`, `alpha`, `spread` (how fast a burst flies apart, m/s) and `spawnCount`. `Drop` also reads `floorY`, the height where drops vanish.
- **Ready for tools that are not in the game yet:** `SandboxFx.Extinguish`, `Hose` and `Saw`. Nothing calls them.
- **Weaker devices:** VFX Graph needs compute shaders and storage buffers. PC and consoles have them; WebGL 2, OpenGL ES and old phones do not, and there none of the particles show. The game itself goes on: sounds, camera shake, the light of a camera flash and the rings on the water do not depend on the graphs. A version for such devices needs a replacement for these, most important first: the splash (`Splash`, `Drop`), dust at grabs and landings (`Dust`), air out of the leaf blower (`Gust`), the star of a camera flash (`Glint`), then the rest, which is decoration.
- **Two players:** effects follow what each game already sees. Nothing about them is sent, so single particles differ between the two screens.
- **Cost:** with everything going off in one view, drawing takes 0.6 ms longer at 15:00 and 0.9 ms at 23:00 (RTX 5080, in the Editor). The sphere particles before this took 31 and 26 ms. `FxCostTests` measures it.
- **Pictures in tests:** VFX graphs only move while a camera draws. A test that draws only for its picture shows no particles; let the camera draw every frame, as `FxPictureTests` does.
- `FxPictureTests` plays every effect in the town and saves pictures when `OSB_SHOTS` is set.

### Hanging poses

`OrangutanPose` picks one of four ways to hang for every hold when the leap starts: one arm, both hands, knees tucked or legs splayed. Ledges and rails never get the splayed one, and lamps and branches are never taken with both hands; at low speed bars are not splayed either. The same way never comes twice in a row. When a big swing carries the body over the hold it is drawn crouching on top, because following the arm would stand it on its head. All of this is looks only.

### Look and light

- **Fur:** `leaf()` in `osb_core.py` is one large pointed tuft. `fur()` in `osb_actors.py` lays them in overlapping rows. Keep them few and big, so the outline shows separate points.
- **Light:** the sun is the **Sun** object. Its direction must match `SUN_PITCH, SUN_YAW` in `osb_core.py`, which place the glow in the painted sky.
- **Shared settings:** while the scene is open, `SandboxLight` raises the shadow and anti-aliasing quality of `ConceptURP`, then puts it back. The camera also uses that asset's second renderer, `ConceptURP_Outdoor_Renderer`, which adds ambient occlusion.
- **Reference shot:** `ReferenceShotTests` hangs the orangutan from the café awning at the angle of the document's gameplay image. Set `OSB_SHOTS` and compare its `reference.png` after changing the art.

### Swing tuning

All jump, grab and swing values are in `Config/OrangutanTuning`.

- A grab keeps only the speed that is square to the arm. Below **Keep At Least**, **Return Share** of the loss comes back along the swing, never more than **Max Return**.
- **Perpendicular Weight** makes Space prefer holds where the arm would meet the flight squarely.
- **Reach Speed**, **Reach Speed Timed** and **Reach Speed Backswing** set the pace of a flight after a release at a standstill, towards the next hold and away from it. **Timed Release Speed** and **Backswing Speed** are the swing speeds at which a release counts fully as one or the other.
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

## Gulls

Perched gulls sit where they stand in the scene. Run at them, drive past or throw something and they burst up together, fly rounds and land on the same spot.

- Food that you carried off and left in the open, 2.6 m or more from you, is stolen after a few seconds. Now and then one takes a snack out of someone's hand.
- Hit or scare the thief and it drops its loot. Eaten food is back on its table.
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

## Tests

**Window > General > Test Runner > PlayMode** has play-throughs of the stunt, the climb, the cart loop, the hill track, the job, props and people, and the hub button. Set the `OSB_SHOTS` environment variable to a folder to save screenshots.

`SandboxCameraTests` plays the stunt holding only W and tapping Space, and hangs from every hold facing four ways. With `OSB_SHOTS` set it also writes `camera_run.txt` and `camera_survey.txt`, which list where the target is off screen or hidden. `camera_run.txt` ends with the largest camera jolt.

`StuntLoopTests` covers the results, the timing, the retry, the finish, the reasons for failing and the E key. It logs a `[Timing]` line: a player who lets go at the best moment against one who does so at the worst, both for one who uses the first pass of a swing and one who waits for the next. `TestBests` gives every test run its own bests, so yours are never touched.

`SwingPoseTests` checks that the body is never drawn upside down, that the hand stays on the hold and that the ways to hang vary. With `OSB_SHOTS` it saves side views (`pose_<way>_<nn>.png`).

`CartDrivingTests` measures the cart: run-up to the café, lap time, kerbs, walls, righting and what the empty cart does during the stunt. Each run logs a `[Cart]` line. The numbers to tune are in `GolfCartConfig`.

`MischiefTests` covers walking by, cameras, snatching and giving back; `GullTests` covers the gulls. Both save pictures with `OSB_SHOTS`.

`WorldTests` tries to get the orangutan and the cart past the edge at many places, and checks that the water moves, boats ride it and props float.

`SceneSetupTests` checks that no reference in the scene is empty and that copied holds and props are picked up.
