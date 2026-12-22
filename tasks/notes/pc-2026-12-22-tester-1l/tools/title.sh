cd "$(dirname "$0")"; python m.py game '{"action":"close"}' | tail -1; python m.py game '{"action":"launch","via":"exe"}' | tail -1
