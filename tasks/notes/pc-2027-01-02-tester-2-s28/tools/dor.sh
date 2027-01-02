#!/bin/bash
# dor.sh <piece> [chars]: the run file alone: headr.py and the piece
d=tasks/notes/pc-2027-01-02-tester-2-s28; { echo "=== piece $1"; cat $d/tools/headr.py $d/tools/$1.py | python scripts/play-hands.py do; } | tee -a $d/output.txt | cut -c1-${2:-700}
