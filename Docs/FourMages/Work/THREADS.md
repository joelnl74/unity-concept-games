# Four Mages: one thread per task

The task list says what is open and how far it is. This page says who may change what. It changes only when a thread starts, ends, or hands over a part. New tasks start from the main chat.

## Who owns what

| Thread | Branch | Owns |
|---|---|---|
| **Main chat**: Four Mages: main chat and tasks | none | Starts every new task, which then sits under it in the app. Keeps the overview |
| **Combining**: Four Mages: combine and build, after playtest 9 | `claude/project-thread-n7cgl6` | The combined version, game code, config, scenes, all tests, video, release text, and from playtest 11 on the public builds. Merges the other branches, one at a time. Only this thread pushes here |
| Review all Four Mages art and effects | `claude/project-thread-jmkop5`, from `claude/project-thread-k7cb6h` | The review is done; stays the check for new pictures. `Art/WardStyleA`: floors, effects, figures, interface pictures, and their scripts |
| Four Mages: three and four players online (NET4) | `claude/four-mages-second-try` | `Assets/Games/FourMages/Online`, the automatic second try for a guest who comes back (done, in playtest 13). Its tests of playtest 10 with four windows are done. Took this part over from "Add multiplayer to Four Mages", which has ended |
| Four Mages: new fights and rewards in level 1 (REWARDS) | `claude/mages-rewards-1-own-upgrade` and so on, one per part, pull requests 11, 13, 14 and 15 | Own upgrade per player, one new upgrade per element, different fights per run, elements that open one by one. Touches `Battle.cs`, `EnemyCrowd.cs` and the upgrade cards in the HUD. SIGNS (signs on the floor that do something) gets its own thread, built on part 4, because both change `Battle.cs` and the floor settings |
| Four Mages: design and plan the town (HUB) | `claude/project-thread-hub-town`, pull request 9 | Only `Docs/FourMages/TOWN.md` and a tab in the design plan. Changes no code. Also says what SAVE has to do |
| Every figure at least 90 (MODELS) | `claude/project-thread-models-fm`, from the art branch | The figures in `Art/WardStyleA`: all eleven redrawn ones are in playtest 13. Only the face of the boss is left here; skeleton, runner, bomber and warrior go to FIGURES. Nothing goes into the game before the owner has seen it. Draws only, so it can run beside the code threads; the combining thread puts new sheets in |
| The same thread: the look of the abbey rooms (LOOK) | `claude/project-thread-look` | Water, light, colour, shadows, floors and props of the three abbey floors: `NorthWalk.unity`, the three `Ground.png`, `NorthWalkLighting`, `FourMagesMood`, `LitFigure.shader`, and the new water and reflection shaders. Not `LookConfig`, `FourMages.unity` or C#. |
| Four Mages: four figures, one more round on B (FIGURES), done, in playtest 15 | `claude/project-thread-figures-b2` | Skeleton, runner, bomber and warrior in `Art/WardStyleA`, from version B with the remarks of the reviewers. Takes these four over from MODELS |
| Four Mages: give every object in the rooms a reason (OBJECTS) | `claude/mages-objects`, built on LOOK | Research on scene composition, a review of every object in the rooms, then changes floor by floor in `NorthWalk.unity`. Done: all three floors; the tomb and its candles in the boss room (3e) were moved by DEPTH |
| Four Mages: more depth, boss room first (DEPTH) | `claude/mages-depth-room`, two commits; the trial itself is on `claude/mages-depth` | Only the boss room, the Bell court on floor 3: its part of `Ground.png`, the group `Depth` in `NorthWalk.unity`, `SeeThrough`, `FarLayer`, and `tools/rooms/depth`. Floors 1 and 2 are finished (`claude/mages-depth-floor-1`, pull request 18) and wait for an answer of a tester about the new walls. The rest of floor 3 is not started and waits for the same answer. The tomb and the candles in the boss room are moved, in playtest 19 |
| Four Mages: deep review of playtest 19 (REVIEW), not started, waits for the owner | `claude/mages-review-19` | Plays the build as mage and warrior; six independent reviewers judge it. Writes only `Docs/FourMages/REVIEW_PLAYTEST_19.md` and changes nothing in the game. Counts as one Unity on the PC while it plays, so plan builds around it |
| Organize Four Mages like Orangutan | `claude/project-thread-5g3s10` | This folder, `.claude/agents/mages-*`, `.claude/skills/mages-*` |

**Order for the scene `NorthWalk.unity`** (set by the main chat): LOOK, all three floors of OBJECTS and the boss room of DEPTH are merged, with the moved tomb. The scene is free for SIGNS, which starts from the combined version at ce778ef7 or later, once the owner has started that thread. Pull request 18 of DEPTH (floors 1 and 2, on hold) changes only pictures, so it is not in the way. The gates of the boss room, in playtest 19, did not touch the scene: they come from their own prefab, `BellCourtGates`, at the west and south openings of the Bell court. No sign may stand in those two openings. The real picture of the gates comes after SIGNS. Only one thread at a time changes this scene, and it starts from the combined version that already has the one before it.

Playtest 19 is public. Playtest 14 brought all four parts of REWARDS, the new rooms (LOOK) and the boss without the flame. REWARDS, LOOK, HUD and NET4 are done. OBJECTS ("give every object in the rooms a reason", `claude/mages-objects`) is done: floors 1 and 2 are in playtest 16, floor 3 is in playtest 18. The scene (`NorthWalk.unity`) is free for SIGNS. The boss room of DEPTH is in playtest 17; its perspective floor is rejected, and its floors 1 and 2 (pull request 18) wait for an answer. FIGURES is done: its skeleton, runner, bomber and warrior are in playtest 15. The letter picker of the lobby was made by the combining thread. HUB is only a plan.

READ is merged and its thread is done; where to tune it stands in [HANDOFF](HANDOFF.md), under "How a crowded fight stays readable". EFFECTS (all spells drawn closer to our reference art) belongs to the art review thread and is finished.

Who draws, changes pictures. Who codes, changes code, config and scenes, and never redraws. The art branch is never merged into the combined version: that would bring in the whole workshop, over 2,000 files and 120 MB. The art thread names a commit, and the combining thread copies the game files of that commit, everything outside `Art/WardStyleA`. One exception: a code file that another open pull request also changes is merged, never copied. A copy would silently undo the other change, even when a dry run shows no conflict.

## One thread at a time

Ask the combining thread before you change one of these. Two threads at once cannot be merged safely.

- Scenes `NorthWalk.unity`, `FourMages.unity`, `Lobby.unity`
- `Battle.cs`, `SpellField.cs`, `EnemyCrowd.cs`
- `LookConfig`, `SwarmConfig`, `HudTexts`
- `BattleHud.uxml` and `.uss`
- `MageCommand` together with `CommandCodec`
- A floor map in `Config` together with its `Ground.png`

A change in rules or maps also means that older public versions cannot join the new one. Say so in your report.

## Rules for every thread

- One task. Something else you notice becomes a row in the task list, not extra work.
- Your own clone and your own branch, started from the combined version. Art starts from the art branch. Push only to your branch.
- Never push to `main`. No pull request into `main` until the owner asks. No purchases, new accounts or changed account settings.
- The repository is public: no names of people outside it, mail addresses, keys, cloud IDs, folders of a PC, reference pictures, or art without a clear licence.
- The disk is nearly full (59 GB free on 2 January). A thread without Unity work makes a clone without the large files. Delete only what you made.
- One Unity at a time per thread. Never audible sound. Stop only programs you started.
- While working, run the tests of what you touched. All tests once at the end.

## When reviewers run

Since 2 January 2027. The owner said: "normally only run the review agents once a new iteration and build is ready otherwise you are spending 90% of the time reviewing the game instead of building it. once a deliverable has been done you can start a iteration loop with 1 implementer and review agent until it reaches the 90 satifiaction level for art or correctness for mechanics that is needed."

1. No reviewers while something is still being made. Look at it yourself and use the tests.
2. When a deliverable is finished: one implementer and one reviewer, in a loop, until art scores 90 or a mechanic is correct.
3. A review of the whole game only when a new build is ready. The review of playtest 19 may run its six reviewers at the same time; the owner allowed that once.
4. Stuck below 90, which means two rounds without a real gain (a gap under 5 points is chance): stop, and send the main chat the score, a picture and the choices. The owner decides then. This fourth point is our own addition.

90 is the goal of the loop, not a condition for a test build. Art that is clearly better than what is in the game, and keeps a fight readable, may go in before it reaches 90. A mechanic must work correctly first. The owner said earlier that builds do not wait for final art.

This replaces the older rule of two blind reviewers for every step. It is for Four Mages only.

## Done means

1. Committed and pushed on your branch, with the combined version merged in and all tests passing.
2. For anything visible: pictures from the running game, old first and new last, and for new art `/mages-art-review`, once the whole deliverable is finished ("When reviewers run").
3. For rules or online: `/mages-online-test`, and a look by `mages-code-reviewer`.
4. A report of at most 200 words: what changed, what was tested with numbers, what was not tested, what the owner has to decide.
5. Your row in the task list moved, and the lines in [HANDOFF.md](HANDOFF.md) that your task made untrue replaced.

Then tell the combining thread, which merges it. Questions for the owner go in your own thread. Questions for the second tester, and everything else for Discord, go to the main chat or to "Organize Four Mages like Orangutan", not straight to the Discord chat. Every post asks the owner for an approval, so they put the news together: one post per playtest with everything in it, and questions in one post at a time. Old posts are never edited, also not when a new playtest comes out.
