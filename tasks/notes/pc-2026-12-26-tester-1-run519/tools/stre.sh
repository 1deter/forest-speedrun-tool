# stre.sh: restart Steam and wait for the log-on
SL="/c/Program Files (x86)/Steam/logs"
"/c/Program Files (x86)/Steam/steam.exe" -shutdown; for i in $(seq 40); do sleep .5; tasklist | grep -qi "^steam.exe" || break; done
n=$(wc -l < "$SL/connection_log.txt"); explorer.exe "C:\Program Files (x86)\Steam\steam.exe"; for i in $(seq 80); do sleep .5; tail -n +$((n+1)) "$SL/connection_log.txt" | grep -q "Logged On.*processing complete" && break; done; echo "steam on after $i half seconds"
