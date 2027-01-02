#!/bin/bash
# do.sh <piece> [chars]: as sitting 37's, with this one's pieces; run in the worktree's root
n=tasks/notes; d=tasks/notes/pc-2027-01-02-tester-2-s38; t=$n/pc-2027-01-02-tester-2-s36/tools; o=$n/pc-2027-01-02-tester-2-s32
{ echo "=== piece $1"; cat $n/pc-2027-01-02-tester-2-s20/tools/head.py $n/pc-2027-01-02-tester-2-s25/tools/c0.py <(head -6 $n/pc-2027-01-02-tester-2-s29/tools/look.py) $n/pc-2027-01-02-tester-2-s31/tools/h.py <([ -n "$OH" ] && cat $n/pc-2027-01-02-tester-2-s33/tools/oh.py) $o/tools/h.py $t/acts.py $t/k.py $t/t4.py $d/tools/$1.py | python scripts/play-hands.py do; } | tee -a $d/output.txt | cut -c1-${2:-600}
