#!/bin/sh
# evidence_all.sh <python> <built mage folder> <work folder>: copies one mage's export into a work folder and writes all evidence and checks. Run from pipeline/.
P=$1; R=$3; mkdir -p $R/export $R/source $R/evidence; cp $2/*.png $R/export/; cp kit.py mage.py anim.py family.py build.py $R/source/; E=$R/evidence; W=../references/01_Ward.png
"$P" evidence.py $R/export/idle_S.png $E/idle_S; "$P" loops.py $R/export $E/loops.png 3; "$P" scene.py $W $R/export/idle_S.png $E/scene; "$P" scene_motion.py $W $R/export $E/motion; "$P" lint.py $R/export/*.png > $E/lint.txt
for c in idle:4:--idle walk:6: cast:3:; do n=${c%%:*}; k=$(echo $c | cut -d: -f2); x=$(echo $c | cut -d: -f3); "$P" zoom.py $R/export $E/${n}_all.png 6 ${n}_S ${n}_E ${n}_N ${n}_W
for f in S E N W; do "$P" ../tools/check.py $R/export/${n}_$f.png 64 64 $k $x > $E/check_${n}_$f.json || echo FAIL $R $n $f; done; done
