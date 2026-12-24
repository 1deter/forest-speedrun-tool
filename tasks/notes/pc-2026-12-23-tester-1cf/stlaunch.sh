# launch the main install from its exe, press Play, wait for the title (own pid only: tester-2's game runs beside)
cd "$(dirname "$0")"; L="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/LogOutput.log"; rm -f "$L"; powershell -NoProfile -Command "Start-Process 'C:\Program Files (x86)\Steam\steamapps\common\The Forest\TheForest.exe' -WorkingDirectory 'C:\Program Files (x86)\Steam\steamapps\common\The Forest'"
for i in $(seq 20); do sleep 1; P=$(python mypid.py | head -1); [ -n "$P" ] && python play.py $P | grep -q Play && break; done; echo $P > pid.txt
for i in $(seq 40); do sleep 1; grep -q -s "Update check\|Run mode: .* from the site" "$L" && break; done; sleep 3; echo pid $P
