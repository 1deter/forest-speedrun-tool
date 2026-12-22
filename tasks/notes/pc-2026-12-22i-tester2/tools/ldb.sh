#!/bin/bash
# ld.sh <n>: builds BProbe<n>, loads it into the running game, clears the bridge's type cache
O=$(cd "$(dirname "$0")/.." && pwd); bash $O/bprobe/build.sh $1
printf "call static:System.Reflection.Assembly LoadFrom $(cygpath -m $O/bprobe/out/BProbe$1.dll)\nset BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null\ncall BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear\n" | QGAME=2 python $O/t/pc.py
