#!/bin/bash
# do.sh <piece> [chars]: sitting 20's head.py (first time: HEAD=1) and the piece, sent to the hands; run in the worktree's root
d=tasks/notes/pc-2027-01-02-tester-2-s24; h=tasks/notes/pc-2027-01-02-tester-2-s20/tools/head.py; [ "$NOHEAD" ] && h=/dev/null
NOHEAD=${NOHEAD}
{ echo "=== piece $1"; cat $h $d/tools/$1.py | python scripts/play-hands.py do; } | tee -a $d/output.txt | cut -c1-${2:-700}
