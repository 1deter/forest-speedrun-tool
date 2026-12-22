cd "$(dirname "$0")"; python m.py game '{"action":"close"}' | tail -1; [ -n "$1" ] && python $1
python m.py game '{"action":"launch","via":"exe"}' | tail -1; python load.py 1 | grep -E "Active|screen"
