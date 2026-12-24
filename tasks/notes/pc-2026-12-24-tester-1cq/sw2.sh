# sw2.sh <label> <x,y>: tool switch, Play pressed, title waited for, the title looked at 6 s after; the monitor runs in the terminal panel
L="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/LogOutput.log"; OLD=$(python mypid.py|head -1); date +%X
python -c "
from h import *
RES(1920,1080); R(['call BepInEx_Manager OverlayPlugin._host.ShowTab updates']) if 0 else None"
python -c "
from h import *
front(); click($2); time.sleep(.5); S('box_$1',w=1000); print('enter',time.strftime('%X')); key(ENT)"
for i in $(seq 200); do sleep .25; P=$(python mypid.py|head -1); [ -n "$P" ] && [ "$P" != "$OLD" ] && python play.py $P | grep -q Play && break; done; echo "new pid $P $(date +%X)"
sleep 2; for i in $(seq 80); do sleep .3; grep -q -s "TitleLine:" "$L" && break; done; echo "title $(date +%X)"; sleep 6; python wshot.py title_$1
grep -n -i -E "SteamAPI|Update: |Profile: |xception" "$L" | cut -c1-200; ls "/c/Program Files (x86)/Steam/steamapps/common/The Forest" | grep appid; cat ../../m_out3.log
