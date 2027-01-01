#!/bin/bash
# doh.sh <piece>: with session 545h's helpers
cd "$(dirname "$0")"; R=../../../..; { echo "=== piece $1"; cat pre-h.py $1.py | (cd $R; python scripts/play-hands.py do); } | tee -a ../output.txt | cut -c1-900
