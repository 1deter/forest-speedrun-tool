# un.sh <json tag>: unpacks that run into ../out/<tag>.run
cd "$(dirname "$0")"; f=$(python -c "import json,sys;print(json.load(open('../out/%s.json'%sys.argv[1]))['f'])" $1); cp "$f" ../out/$1.run.fpk
dotnet run --no-build -c Release --project /c/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/pensive-williams-6912a5/tools/RunUnpack -- "$(cygpath -w $PWD/../out/$1.run.fpk)"; ls -la ../out/$1.run
grep '^wp|' ../out/$1.run | head -3 | cut -c1-200
