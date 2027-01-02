#!/bin/bash
# Drives an open Unity Editor of this clone through the Unity CLI. The package com.unity.pipeline must be in the clone,
# but never commit it. Pictures go to a folder "shots" beside the clone.
#   game.sh compile            compile and show the errors
#   game.sh test               all tests of Four Mages
#   game.sh run  File.cs Class.Method     run an editor script
#   game.sh play Class.Method  play the open scene with a simulated player (PlayThrough.cs), then stop
# LIMIT=400 gives a run more seconds.
here=$(cd "$(dirname "$0")" && pwd); root=$(cd "$here/../../.." && pwd); P=$(cygpath -m "$root"); cd "$root" || exit 1
mkdir -p ../shots/video
run() { unity command script run --project-path "$P" --timeout "${LIMIT:-110}" --file "$1" --entry "$2" 2>&1 | grep -v '^diagnostics' | cut -c1-6000 | head -40; }
case $1 in
  compile)
    unity command script recompile --project-path "$P" > /dev/null 2>&1
    for i in $(seq 60); do sleep 2; o=$(unity command script recompile_status --project-path "$P" 2>&1); echo "$o" | grep -qE 'completed|up_to_date' && break; done
    echo "$o" | grep -v '^ *$' | head -40
    # Without memory the compiler stops without naming an error, and the tests would then run the old code
    if echo "$o" | grep -q 'compilationFailed: true'; then echo "NOT COMPILED: see the log of the Editor"; exit 1; fi;;
  test)
    unity command test run --project-path "$P" --mode editor --filter ConceptGames.FourMages > ../test.txt 2>&1
    echo "passed $(grep -cE 'Passed  ' ../test.txt) failed $(grep -cE 'Failed  ' ../test.txt)"
    grep -A4 'Failed  ' ../test.txt | cut -c1-300 | head -60;;
  run) run "$(cygpath -m "$here/$2")" "$3";;
  play)
    unity command editor.playmode start --project-path "$P" > /dev/null 2>&1; sleep 9
    run "$(cygpath -m "$here/PlayThrough.cs")" "$2"
    unity command editor.playmode stop --project-path "$P" > /dev/null 2>&1;;
  *) sed -n 2,9p "$0";;
esac
