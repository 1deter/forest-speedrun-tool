#!/bin/bash
# do.sh <piece> [chars]: head.py and the piece, sent to the hands; run in the worktree's root
d=tasks/notes/pc-2027-01-02-tester-2-s17; { echo "=== piece $1"; cat $d/tools/${HEAD:-head}.py $d/tools/$1.py | python scripts/play-hands.py do; } | tee -a $d/output.txt | cut -c1-${2:-700}
