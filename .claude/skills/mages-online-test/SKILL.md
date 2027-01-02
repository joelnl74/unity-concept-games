---
name: mages-online-test
description: "Four Mages: play a build with two to four windows on this PC and check that they stay equal."
argument-hint: "[path of FourMages.exe] [players 2-4] [lag in ms]"
---

Test $ARGUMENTS. Default: two players, no lag. Flags are in Assets/Games/FourMages/Online/Scripts/Testing/OnlineFlags.cs; read them first, they may have changed.

1. Host: `FourMages.exe -fmHost -fmStart <players> -fmPlay -fmSilent`. Each guest: `FourMages.exe -fmJoin -fmProfile <b, c, d> -fmPlay -fmSilent`. Always `-fmSilent`. This uses no internet. A mage without `-fmLevel 3` counts as new and begins the first floor with fire only: test both.
2. Once without lag, once with `-fmLag 80` on a guest.
3. Look at a picture of every window in the first room, at a stair and at the boss. Same room, same enemies, same health?
4. Read the log of every window: errors, checksum differences, how often a guest had to fetch the whole fight.
5. For a change to joining, leaving or stairs: close a guest in the middle of a fight, let it come back, and leave one behind at the stairs.
6. Close only the windows you started.

Report per run: players, lag, how far they got, differences, errors. This does not test Unity Relay, two homes or a real controller; say so.
