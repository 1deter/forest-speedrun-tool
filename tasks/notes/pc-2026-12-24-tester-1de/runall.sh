cd "$(dirname "$0")"; L="C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/determined-keller-cd3723"
(cd $L && python scripts/loop.py lock take alone --by tester-1 --wait 60) || exit 1
for x in "f504 c" "d503 c" "d503 d" "f504 d"; do echo "##### $x $(date +%T)"; bash costs.sh $x; done
(cd $L && python scripts/loop.py lock release alone --by tester-1); echo ALLDONE
