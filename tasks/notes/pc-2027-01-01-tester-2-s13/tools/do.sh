#!/bin/bash
cd /c/ForestCopies/mg/t; { echo "=== piece $1"; cat pre.py lib9.py hand.py lib11.py m.py $2 $1.py | (cd "C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/cranky-payne-d45601"; python scripts/play-hands.py do); } | tee -a ../output.txt | cut -c1-1500
