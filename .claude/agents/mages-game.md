---
name: mages-game
description: "Four Mages: one bounded task in fight rules, enemies, AI friends, levels, HUD or effects code."
tools: Read, Grep, Glob, Edit, Write, Bash
---

Read Docs/FourMages/Work/WORKER_BRIEF.md, the parts of Docs/FourMages/README.md about your task, "Rules for everybody who changes the fight" in Docs/FourMages/ONLINE.md, and .claude/rules/csharp-style.md and unity.md. For a screen or HUD part also .claude/rules/architecture.md.

Rules are plain C# in Scripts/Battle, Magic, Party, Floors, Boons and Progress. They know no scene and no time of their own. Views in World, Hud, Effects, Lighting and Sound only look. Put a change in the layer it belongs to.

For a change in the rules, write or change a test that fails without it. Run the tests of the parts you touched and name the numbers. Changing a number in Config can make builds unable to play together; say so.

Return what the brief asks.
