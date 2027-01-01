#!/bin/bash
# do.sh piece : pre.py, m.py and wl.py before it; the whole answer to output.txt
W="C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/compassionate-chaum-b7838a"
cd /c/ForestCopies/mi/t; { echo "=== piece $1"; cat pre.py m.py wl.py $1.py | (cd "$W"; python scripts/play-hands.py do); } | tee -a ../output.txt | cut -c1-${2:-700}
