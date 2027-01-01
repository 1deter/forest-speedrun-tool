#!/bin/bash
# do.sh <head> <piece> [chars]: the head's helpers and the piece, sent to the hands
cd /c/ForestCopies/mk/t; { echo "=== piece $2"; cat $1.py $2.py | (cd "C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/funny-allen-73408a"; python scripts/play-hands.py do); } | tee -a ../output.txt | cut -c1-${3:-900}
