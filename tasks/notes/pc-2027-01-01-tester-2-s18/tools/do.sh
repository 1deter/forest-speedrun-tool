#!/bin/bash
# do.sh <piece> [chars]: the helpers and the piece, sent to the hands
cd /c/ForestCopies/ml/t; { echo "=== piece $1"; cat head.py $1.py | (cd "C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/exciting-khayyam-baaa5b"; python scripts/play-hands.py do); } | tee -a ../output.txt | cut -c1-${2:-700}
