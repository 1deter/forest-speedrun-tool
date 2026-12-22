# step.sh <picture> <sendinput args...>
n=$1; shift; cd /c/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/elastic-meninsky-51e915
python scripts/sendinput.py "$@"; sleep ${WAIT:-1}; cd /c/ForestCopies/t39/tools; python w.py $n
