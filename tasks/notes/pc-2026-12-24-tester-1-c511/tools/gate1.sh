cd "$(dirname "$0")"; T=$PWD; P="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/plugins"; W=xenodochial-franklin-3ffcd1
export E2E_SITE=http://127.0.0.1:5085 E2E_TOKFILE="$(cygpath -m $T/../../ltok.txt)"
cl(){ cd "$T"; [ -n "$(python mypid.py)" ] && python m.py game '{"action":"close"}' | tail -1; sleep 2; [ -z "$(python mypid.py)" ] || { echo STILL OPEN; exit 1; }; }
cl; cp ../dll/c511/*.dll "$P/"; bash e2e.sh $W e2e511.txt; cp "$P/../LogOutput.log" ../../log_e2e511.txt
cl; rm "$P/ForestOverlay.Practice.dll"; bash e2e.sh $W e2erun511.txt launch runmode; cp "$P/../LogOutput.log" ../../log_e2erun511.txt; cl
