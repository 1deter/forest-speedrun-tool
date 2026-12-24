# alone.sh <wait s> <cmd...>: the alone lock, real input allowed only inside it, freed at once
cd "$(dirname "$0")"; L="C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/focused-hertz-f94918"; T=$PWD; w=$1; shift
(cd $L && python scripts/loop.py lock take alone --by tester-1 --wait $w) || { echo NO LOCK, nothing sent; exit 1; }
rm -f NOINPUT; echo "alone from $(date +%T)"; timeout 240 "$@"; touch NOINPUT; (cd $L && python scripts/loop.py lock release alone --by tester-1); echo "until $(date +%T)"
