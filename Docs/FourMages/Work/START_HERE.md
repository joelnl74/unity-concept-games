# Four Mages: start here

Every task has its own thread, with a clean context. A thread reads this folder, does one task, hands it over and ends. Orangutan Sandbox works the same way.

## Read, in this order

1. [HANDOFF.md](HANDOFF.md): what the game is now, what was decided, the traps, how to test and build.
2. [THREADS.md](THREADS.md): who owns which part and branch, the rules for every thread, and when a task is done.
3. Your row in the task list, the document "Four Mages: progress and tasks". It is private; the link is in the project notes.
4. Only what your task needs:

| Your task | Read |
|---|---|
| Rules of the fight, enemies, AI friends, levels | [README](../README.md), [ONLINE](../ONLINE.md) "Rules for everybody who changes the fight" |
| Online, lobby, builds | [ONLINE](../ONLINE.md) |
| Anything drawn or lit | [STYLE](../STYLE.md), [ART_WORKFLOW](../ART_WORKFLOW.md), [ART_SOURCES](../ART_SOURCES.md), and `Art/WardStyleA/v2/HANDOVER.md` on the art branch |
| Screens and HUD | `.claude/rules/architecture.md`, [STYLE](../STYLE.md) |
| Any C# | `.claude/rules/csharp-style.md`, `.claude/rules/unity.md` |

Do not read old review files or whole chat histories. If something you needed was not here, say so in your closing report, so that it gets added.

## Roles and checks

| Name | For |
|---|---|
| `mages-game` | One task in rules, enemies, AI friends, HUD or effects code |
| `mages-online` | One task in lobby, steps or connection |
| `mages-art` | One set of pictures or one floor |
| `mages-art-reviewer` | Blind look at old and new pictures, read only |
| `mages-code-reviewer` | Fresh look at a change before it is combined, read only |
| `/mages-art-review` | Runs the blind comparison |
| `/mages-online-test` | Plays the game with two to four windows on one PC |

Reviewers start only when a deliverable is finished, one at a time, and never while something is still being made: see "When reviewers run" in [THREADS.md](THREADS.md).

A thread may use these helpers. A helper gets [WORKER_BRIEF.md](WORKER_BRIEF.md) and starts no helpers of its own.
