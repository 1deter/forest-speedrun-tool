#!/bin/bash
cd "$(dirname "$0")"; R=../../../../..; { echo "=== piece $1"; cat pre.py $1.py | python $R/scripts/play-hands.py do; } | tee -a ../output.txt | cut -c1-900
