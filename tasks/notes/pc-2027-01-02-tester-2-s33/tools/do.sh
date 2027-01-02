#!/bin/bash
# do.sh <piece> [chars]: the heads of sittings 20, 25, 29, 31, 32 and the piece, sent to the hands; run in the worktree's root
n=tasks/notes; d=$n/pc-2027-01-02-tester-2-s33
{ echo "=== piece $1"; cat $n/pc-2027-01-02-tester-2-s20/tools/head.py $n/pc-2027-01-02-tester-2-s25/tools/c0.py <(head -6 $n/pc-2027-01-02-tester-2-s29/tools/look.py) <(head -3 $n/pc-2027-01-02-tester-2-s29/tools/b2v.py) $n/pc-2027-01-02-tester-2-s31/tools/h.py $n/pc-2027-01-02-tester-2-s32/tools/h.py $d/tools/oh.py $d/tools/$1.py | python scripts/play-hands.py do; } | tee -a $d/output.txt | cut -c1-${2:-700}
