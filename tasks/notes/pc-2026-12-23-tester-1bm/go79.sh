# go79.sh <dll folder>: window size back, close, those two DLLs in, launch, console cheat on, slot 1
cd "$(dirname "$0")"; P="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/plugins"
tasklist | grep -qi TheForest.exe && python -c "from h import *
RES(2560,1664)"; python m.py game '{"action":"close"}' | tail -1
python cfg.py set Runs.RecordActors=${2:-true}; cp "$1/ForestOverlay.dll" "$1/ForestOverlay.Practice.dll" "$P/" && sha256sum "$P"/ForestOverlay*.dll | cut -c1-12
bash stlaunch.sh 2>/dev/null; python -c "from h import *
R(['set static:Cheats DebugConsole true'])"; python load.py 1 | tail -1; python -c "from h import *
RES(1920,1080)"
