# fl.sh: fast start; ready once the profile is read and the bridge answers (0.5 s polls), then 5 s for the file to be written
cd "$(dirname "$0")"; G="/c/Program Files (x86)/Steam/steamapps/common/The Forest"; L="$G/BepInEx/LogOutput.log"; rm -f "$L"; T=$SECONDS
powershell -NoProfile -Command "Start-Process '$(cygpath -w "$G")\\TheForest.exe' -WorkingDirectory '$(cygpath -w "$G")'"
for i in $(seq 40); do sleep .5; P=$(python mypid.py | head -1); [ -n "$P" ] && python play.py $P | grep -q Play && break; done; echo $P > pid.txt
for i in $(seq 60); do sleep .5; grep -q -s "HUD profile: .* (" "$L" && break; done; sleep 5; echo "pid $P, $((SECONDS-T)) s"
