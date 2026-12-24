# e2e.sh <out> [names]: the suite against the local site, exe start
N=C:/Users/user/AppData/Local/Temp/claude/s/845316217212/scratchpad; W=C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/fervent-wright-daa7da; O=$1; shift
export E2E_SITE=http://127.0.0.1:5085 E2E_TOKFILE=$N/ltok.txt; cd $W; python "C:/Users/user/AppData/Local/Temp/claude/s/157813887221/scratchpad/t/tools/e2eexe.py" $W "$@" --by tester-1 > $N/$O 2>&1; echo "exit $?"; grep -v "  ok" $N/$O | grep -v "^hygiene" | cut -c1-300 | tail -25
