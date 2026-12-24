# launch through Steam, press Play, wait for the title
cd "$(dirname "$0")"; powershell -NoProfile -Command "Start-Process 'steam://rungameid/242760'"
for i in $(seq 40); do sleep 1; P=$(tasklist //FI "IMAGENAME eq TheForest.exe" //FO CSV //NH | grep -i forest | cut -d'"' -f4); [ -n "$P" ] && python play.py $P | grep -q Play && break; done; echo $P > pid.txt
L="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/LogOutput.log"; for i in $(seq 40); do sleep 1; grep -q "Update check\|Run mode: .* from the site" "$L" && break; done; sleep 4; echo pid $P
