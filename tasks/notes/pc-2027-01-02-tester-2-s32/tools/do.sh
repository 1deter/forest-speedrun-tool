#!/bin/bash
# do.sh <piece> [chars]: the head (sitting 20's, sitting 25's c0, sitting 29's helpers, tools/h.py) and the piece, sent to the hands; run in the worktree's root
n=tasks/notes; d=$n/pc-2027-01-02-tester-2-s32
{ echo "=== piece $1"; cat $n/pc-2027-01-02-tester-2-s20/tools/head.py $n/pc-2027-01-02-tester-2-s25/tools/c0.py <(head -6 $n/pc-2027-01-02-tester-2-s29/tools/look.py) <(cat $n/pc-2027-01-02-tester-2-s29/tools/b2v.py | head -3) $n/pc-2027-01-02-tester-2-s31/tools/h.py $d/tools/h.py $d/tools/$1.py | python scripts/play-hands.py do; } | tee -a $d/output.txt | cut -c1-${2:-700}
