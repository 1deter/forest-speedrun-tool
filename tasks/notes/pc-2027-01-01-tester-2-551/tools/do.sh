#!/bin/bash
# do.sh <piece>: cave pieces (c*) get the cave plays' helpers, molotov pieces (m*) those of the T-2283 play
cd "$(dirname "$0")"; R=../../../..; A=../../pc-2027-01-01-tester-2-2281/tools; B=../../pc-2027-01-01-tester-2-2281b/tools; M=../../pc-2027-01-01-tester-2-t2283/tools; T=piece.tmp
case $1 in c*) (cd $A; cat pre.py sl.py rs.py 8.py t.py aw.py new.py cv.py st.py lib9.py) > $T; cat $B/lib.py cave.py >> $T;; *) cat $M/pre.py $M/lib9.py $M/hand.py > $T; [ -f mol.py ] && cat mol.py >> $T;; esac
cat $1.py >> $T; { echo "=== piece $1"; (cd $R; python scripts/play-hands.py do < tasks/notes/pc-2027-01-01-tester-2-551/tools/$T); } | tee -a ../output.txt | cut -c1-${2:-900}; rm -f $T
