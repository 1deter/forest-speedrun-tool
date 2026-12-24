# title2.sh: presses Play, waits for the title and the bridge
L="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/LogOutput.log"; T=$(date +%s)
for i in $(seq 100); do sleep .4; P=$(python mypid.py|head -1); [ -n "$P" ] && python play.py $P | grep -q Play && break; done; echo "pid $P"
for i in $(seq 80); do sleep .4; [ $(stat -c %Y "$L") -gt $T ] && grep -q "TitleLine:" "$L" && break; done; sleep 1; tail -c 300 ../../m_out3.log
