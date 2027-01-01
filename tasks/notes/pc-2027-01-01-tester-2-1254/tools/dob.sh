#!/bin/bash
# do.sh <piece>: the helpers and the piece, sent to the hands
cd "$(dirname "$0")"; R=../../../..; { echo "=== piece $1"; cat pre.py lib.py bl.py 30.py $1.py | (cd $R; python scripts/play-hands.py do); } | tee -a ../../pc-2027-01-01-tester-2-s8c/output.txt | cut -c1-900
