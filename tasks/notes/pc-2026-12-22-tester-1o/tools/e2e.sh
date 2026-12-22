# e2e.sh <worktree> <out> <args>: the suite through the exe launch, the game lock freed first
S=/c/Users/user/AppData/Local/Temp/claude/s/236267899169/scratchpad; W=/c/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/$1; O=$2; shift 2
cd $W; python scripts/loop.py lock release game --by tester-1 >/dev/null; python "$(cygpath -w $S/t/tools/e2eexe.py)" "$(cygpath -w "$W")" "$@" --by tester-1 > $S/$O 2>&1; grep -v "  ok" $S/$O | grep -v "^hygiene" | tail -30
