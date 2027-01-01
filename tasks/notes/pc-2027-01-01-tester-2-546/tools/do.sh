#!/bin/bash
# do.sh <piece>: the helpers and the piece, sent to the hands
cd "$(dirname "$0")"; R=../../../..; { echo "=== piece $1"; cat pre.py pre-camp.py pre-546.py pre4.py pre-all.py $1.py | (cd $R; python scripts/play-hands.py do); } | tee -a ../output.txt | cut -c1-1300
