# rst3.sh: Enter on RESTART TO INSTALL, press Play! in the new game, wait for its title
B="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx"; L="$B/LogOutput.log"; A=$(python mypid.py); T=$SECONDS; cp "$L" ../../log_$1.txt
python -c "from h import *; key(ENT)"
while [ $((SECONDS-T)) -lt 40 ]; do sleep .3; P=$(python mypid.py|head -1); [ -n "$P" ] && [ "$P" != "$A" ] && break; done; echo "old $A new $P after $((SECONDS-T)) s"; cp "$L" ../../log_$1.txt; rm -f "$L"
for i in $(seq 40); do python play.py $P | grep -q Play && break; sleep .3; done
for i in $(seq 100); do sleep .3; grep -q -s "Update check" "$L" && break; done; sleep 1.5; echo "title $((SECONDS-T)) s"
