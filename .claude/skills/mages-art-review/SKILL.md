---
name: mages-art-review
description: "Four Mages: compare old and new game pictures blind, before new art goes into a playtest."
argument-hint: "[folder with old pictures] [folder with new pictures]"
---

Compare $ARGUMENTS. This changes no art and no game files.

1. Both sets need the same scenes under the same file names: first room, one ordinary room per floor, a crowded fight, a party spell, the boss. At least eight pairs from the running game, not from drawings. Missing pictures stay "not reviewed".
2. Make a new folder outside the repository with Docs/FourMages/STYLE.md, the target pictures, and the sets as `set_K` and `set_Q`. Swap the sides for some pairs and keep the key outside that folder. No file name, date or note may show which is newer.
3. Start one fresh `mages-art-reviewer` with only that folder. One is enough, and only when the deliverable is finished; see "When reviewers run" in Docs/FourMages/Work/THREADS.md.
4. Open the key. New goes in when it wins or ties overall and no pair became harder to read. Where old wins, keep old for that piece.
5. Report: won, tied, lost per pair; the faults, each marked drawing or game; the one next step. Give a score only when the task has a target, such as 90 against our own references; otherwise leave scores out.

A word from the owner or the second tester outranks every reviewer. What they approved is not criticised again; see the decisions in Docs/FourMages/Work/HANDOFF.md.
