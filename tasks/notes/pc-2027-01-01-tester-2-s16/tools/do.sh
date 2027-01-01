#!/bin/bash
# do.sh piece [more heads] : pre, lib9, hand, lib11, m before it
cd /c/ForestCopies/mj/t; p=$1; shift; { echo "=== piece $p"; cat pre.py lib9.py hand.py lib11.py m.py "$@" $p.py | (cd "C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/suspicious-kepler-8704b2"; python scripts/play-hands.py do); } | tee -a ../output.txt | cut -c1-1500
