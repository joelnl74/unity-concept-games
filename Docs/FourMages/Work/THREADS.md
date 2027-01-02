# Four Mages: one thread per task

The task list says what is open and how far it is. This page says who may change what. It changes only when a thread starts, ends, or hands over a part. New tasks start from the main chat.

## Who owns what

| Thread | Branch | Owns |
|---|---|---|
| **Main chat**: Four Mages: main chat and tasks | none | Starts every new task, which then sits under it in the app. Keeps the overview |
| **Combining**: Build co-op magic roguelike slice | `claude/project-thread-n7cgl6` | The combined version, game code, config, scenes, all tests, video, release text. Merges the other branches. Until playtest 9 is out; then a fresh thread takes over |
| Add multiplayer to Four Mages | `claude/project-thread-o5kuv3` | `Assets/Games/FourMages/Online`, the lobby, going to the next floor together, public builds |
| Review all Four Mages art and effects | `claude/project-thread-jmkop5`, from `claude/project-thread-k7cb6h` | The review is done; stays the check for new pictures. `Art/WardStyleA`: floors, effects, figures, interface pictures, and their scripts |
| Four Mages: three and four players online (NET4) | none | Only tests, first with playtest 8 and again with playtest 9. Changes no code |
| Let AI friends pick different classes (FRIENDS) | `claude/project-thread-dkbe41`, not pushed yet on 2 January | `AiMage`, the new `AiFriend`, `PartyRoom`; one line each in `PartyOnline`, `OnlineConfig`, `AutoPilot` |
| Add mage blink and hidden spell combos (SPELLS) | `claude/project-thread-db7vfr`, not pushed yet on 2 January | Recipes, `SpellField`, `LookConfig`, `EffectsConfig`, spell views, HUD; a small part of `Battle`; one call in `AiMage.Plan`, agreed with FRIENDS |
| Give every room a landmark (ROOMS) | `claude/project-thread-9nk17b` | Done at `f0b7009`, waits for the merge |
| Every figure at least 90 (MODELS) | its own, from the art branch | The figures in `Art/WardStyleA`: brute, archer, boss, mages; the warrior goes first once the owner has chosen its reference. Nothing goes into the game before the owner has seen it. Draws only, so it can run beside the code threads; the combining thread puts new sheets in |
| Organize Four Mages like Orangutan | `claude/project-thread-5g3s10` | This folder, `.claude/agents/mages-*`, `.claude/skills/mages-*` |

FRIENDS and SPELLS are for after playtest 9. Suggested merge order: pull request 3 (changes `Battle.cs` too), playtest 9, FRIENDS, SPELLS. The combining thread decides. Then READ and HUD, each after the one before is merged, because they change the same look and HUD code.

READ ("Make fights easier to read") has its own thread, which waits for playtest 9 and SPELLS. Its work is the table of seven points for the game and the "Open list for the game" in `Art/WardStyleA/v2/HANDOVER.md` (`de6a12d` on `claude/project-thread-jmkop5`), first more base light: the open floor goes from 22 to 38 of 255 towards 55, with enemies and heroes clearly brighter than it, plus the gate of the Sluice hall that is often cut off at the top. EFFECTS (steam, storm clouds, magma, lightning closer to the references) is for the art review thread, after SPELLS is merged. It looks at the final pictures of SPELLS first, because SPELLS already improves ten effects, and only draws what is still below 90.

Who draws, changes pictures. Who codes, changes code, config and scenes, and never redraws.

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

## Done means

1. Committed and pushed on your branch, with the combined version merged in and all tests passing.
2. For anything visible: pictures from the running game, old first and new last, and `/mages-art-review` for new art.
3. For rules or online: `/mages-online-test`, and a look by `mages-code-reviewer`.
4. A report of at most 200 words: what changed, what was tested with numbers, what was not tested, what the owner has to decide.
5. Your row in the task list moved, and the lines in [HANDOFF.md](HANDOFF.md) that your task made untrue replaced.

Then tell the combining thread, which merges it. Questions for the owner go in your own thread. Questions for the second tester go through the Discord chat.
