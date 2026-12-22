# launch.sh [slot]: launch from the exe, load the slot (default 1)
cd "$(dirname "$0")"; python m.py game '{"action":"launch","via":"exe"}' | tail -1; python load.py ${1:-1} | grep -E "Active|screen"
