#!/bin/bash
# do.sh <piece>: the last play's helpers, this play's lib.py and the piece, sent to the hands
cd "$(dirname "$0")"; R=../../../..; O=../../pc-2027-01-01-tester-2-2281/tools
{ echo "=== piece $1"; (cd $O; cat pre.py sl.py rs.py 8.py t.py aw.py new.py cv.py st.py lib9.py); cat lib.py $1.py; } > /tmp/piece.$$; { echo "=== piece $1"; (cd $R; tail -n +2 /tmp/piece.$$ | python scripts/play-hands.py do); } | tee -a ../output.txt | cut -c1-${2:-1500}; rm -f /tmp/piece.$$
