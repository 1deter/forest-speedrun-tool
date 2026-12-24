# stst.sh: restart Steam (denis' ok, 2026-12-23), start the game through it to the title
G="/c/Program Files (x86)/Steam/steamapps/common/The Forest"; SL="/c/Program Files (x86)/Steam/logs"
"/c/Program Files (x86)/Steam/steam.exe" -shutdown; for i in $(seq 40); do sleep .5; tasklist | grep -qi "^steam.exe" || break; done
N=$(wc -l < "$SL/connection_log.txt"); powershell -NoProfile -Command "Start-Process 'C:\Program Files (x86)\Steam\steam.exe'"; for i in $(seq 60); do sleep .5; tail -n +$N "$SL/connection_log.txt" | grep -q "Logged On.*processing complete" && break; done; sleep 3
bash stgo.sh
