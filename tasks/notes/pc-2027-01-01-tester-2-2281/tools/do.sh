#!/bin/bash
# do.sh <piece>: the helpers and the piece, sent to the hands
cd "$(dirname "$0")"; R=../../../..; { echo "=== piece $1"; cat pre.py sl.py rs.py 8.py t.py aw.py new.py cv.py st.py lib9.py $1.py | (cd $R; python scripts/play-hands.py do); } | tee -a ../output.txt | cut -c1-${2:-1500}
