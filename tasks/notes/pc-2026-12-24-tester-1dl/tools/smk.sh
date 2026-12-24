# smk.sh: v0.24.506's release files, exe start, the smoke spot in
cd "$(dirname "$0")"; B="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx"
[ -n "$(python mypid.py)" ] && python m.py game '{"action":"close"}' | tail -1; sleep 1; [ -n "$(python mypid.py)" ] && { echo still open; exit 1; }
cp ../dll/rel506/ForestOverlay*.dll "$B/plugins/"; cp ../../zz-smk.txt "$B/config/ForestOverlay/segments/"; bash exs.sh
