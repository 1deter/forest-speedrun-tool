# dep.sh <build dir> [run]: close, put that build in (run = the run file alone), start to the title
cd "$(dirname "$0")"; P="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/plugins"; [ -n "$(python mypid.py)" ] && python m.py game '{"action":"close"}' | tail -1
cp ../dll/$1/*.dll "$P/"; [ "$2" = run ] && rm "$P/ForestOverlay.Practice.dll"; bash fl.sh; python -c "from h import *; RES(1920,1080)"
