# al.sh script.py : runs it with the alone lock held
cd /c/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/festive-mendeleev-ae4412
timeout 60 python scripts/loop.py lock take alone --by tester-2 --wait 40 >/dev/null && (cd /c/ForestCopies/t56/tools; python "$@"); python scripts/loop.py lock release alone --by tester-2
