# swap.sh <dll folder>: close, put the build in, start, load slot 5
PL="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/plugins"
cp "$PL/../LogOutput.log" ../log_before_$(date +%H%M%S).txt
python -c "from lab import *; print(g.call('game',{'action':'close'}))" | tail -1 | cut -c1-200
cp "$1"/ForestOverlay.dll "$1"/ForestOverlay.Practice.dll "$PL/" && cmp "$1/ForestOverlay.dll" "$PL/ForestOverlay.dll" && python a_start.py 2>&1 | tail -3 | cut -c1-200
