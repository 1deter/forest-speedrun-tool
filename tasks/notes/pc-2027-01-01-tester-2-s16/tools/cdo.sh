#!/bin/bash
# cdo.sh c*|m* : the cave's or the molotov's heads before the piece
cd /c/ForestCopies/mj/t; h=cavehead.py; case $1 in m*) h=molhead.py;; esac
{ echo "=== piece $1"; cat $h $1.py | (cd "C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/suspicious-kepler-8704b2"; python scripts/play-hands.py do); } | tee -a ../output.txt | cut -c1-${2:-900}
