# rst.sh: Enter on RESTART TO INSTALL, Play pressed, title waited for (165 s at most)
L="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/LogOutput.log"; OLD=$(python mypid.py|head -1)
python -c "
from h import *
front(); key(ENT); print('enter',time.strftime('%X'))"
T=$SECONDS
while [ $((SECONDS-T)) -lt 160 ]; do sleep .3; P=$(python mypid.py|head -1); [ -n "$P" ] && [ "$P" != "$OLD" ] && python play.py $P | grep -q Play && break; done; echo "new pid $P after $((SECONDS-T)) s"
[ -z "$P" ] && exit 1
sleep 2; for i in $(seq 80); do sleep .3; grep -q -s "TitleLine:" "$L" && break; done; echo "title $((SECONDS-T)) s"; sleep 6; python wshot.py up2
grep -n -i -E "SteamAPI|staged|Update|xception" "$L" | grep -v -E "ClipWatch|FastBuild|Pathfinding|Keys:" | cut -c1-220
