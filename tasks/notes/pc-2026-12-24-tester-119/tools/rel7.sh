# rel7.sh [run]: Release files of 508 (run = the run file alone), to the title
cd "$(dirname "$0")"; P="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/plugins"
[ -n "$(python mypid.py)" ] && python m.py game '{"action":"close"}' | tail -1
cp ../dll/rel508/*.dll "$P/"; [ "$1" = run ] && rm "$P/ForestOverlay.Practice.dll"; ls "$P"; bash fl.sh
