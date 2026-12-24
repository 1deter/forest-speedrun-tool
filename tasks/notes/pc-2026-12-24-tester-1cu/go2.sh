# go2.sh <build> <tracker true|false>: close, that build, fresh start with the game's console allowed, slot 1 loaded
cd "$(dirname "$0")"; P="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/plugins"
[ -n "$(python mypid.py)" ] && python m.py game '{"action":"close"}' | tail -1; [ -n "$(tasklist | grep -i TheForest.exe)" ] && { echo still open; exit 1; }
cp ../dll/$1/*.dll "$P/" || exit 1; python cfg.py set Diagnostics.AllocationTrackerAtStartup=$2; bash fl.sh
python -c "import quick as q; print(q.bridge(['set static:Cheats DebugConsole true'])[:90])"; python load.py 1 | tail -1; grep -m1 "loading (net35" "$P/../LogOutput.log"
