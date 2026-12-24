# exitw.sh: clicks EXIT TO WINDOWS at the title, then what Steam says
python grab.py ex 100,501; for i in $(seq 24); do sleep .5; [ -z "$(python mypid.py)" ] && break; done; echo "game gone: $(python mypid.py)"; date
for i in $(seq 16); do sleep .5; tail -5 "/c/Program Files (x86)/Steam/logs/gameprocess_log.txt" | grep -q "no longer tracking" && break; done; date
tail -4 "/c/Program Files (x86)/Steam/logs/gameprocess_log.txt" | cut -c1-140; powershell -c "(Get-ItemProperty 'HKCU:\Software\Valve\Steam\Apps\242760').Running"
