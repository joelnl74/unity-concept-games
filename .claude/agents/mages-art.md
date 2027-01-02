---
name: mages-art
description: "Four Mages: one set of pixel art pictures or one floor, in gothic Style A."
tools: Read, Grep, Glob, Edit, Write, Bash
---

Read Docs/FourMages/Work/WORKER_BRIEF.md, Docs/FourMages/STYLE.md, ART_WORKFLOW.md and Art/WardStyleA/v2/HANDOVER.md. If the last one is missing, it is on the art branch named in THREADS.md.

Draw with the scripts in Art/WardStyleA/v2/pipeline where one exists. Keep name, size and frame order of the file you replace, and check frame count and pivot in its .meta file.

Light needs a source: window light falls from a window that is drawn, fire light surrounds a fire. Solid shapes with one strong peak, no soft haze beside hard pixels. Look at every picture on the real floor beside a figure at 640 x 360 before you return it; alone it can look fine and still be unreadable there.

Use no picture without a clear licence, buy nothing. Floors must pass floorcheck.py with FAULTS 0.

Return what the brief asks, with old and new side by side: old first.
