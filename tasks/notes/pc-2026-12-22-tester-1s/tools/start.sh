# start.sh: starts the installed game's exe, presses Play, waits for the title; prints the pid
G='C:\Program Files (x86)\Steam\steamapps\common\The Forest'
cd "$(dirname "$0")"; powershell -NoProfile -Command "(Start-Process '$G\\TheForest.exe' -WorkingDirectory '$G' -PassThru).Id" | tr -d '\r' > pid.txt; P=$(cat pid.txt)
for i in $(seq 30); do sleep 1; python play.py $P | grep -q Play && break; done
for i in $(seq 60); do sleep 1; grep -q "Update check\|Run mode: .* from the site" "$G/BepInEx/LogOutput.log" && break; done; sleep 3; echo pid $P
