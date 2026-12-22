# swap.sh <worktree>: close, deploy, launch, load slot 1
cd "$(dirname "$0")"; python m.py game '{"action":"close"}' | tail -1
powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$PWD/deploy.ps1")" $1 | grep -E 'Error|same|Deployed'
python m.py game '{"action":"launch","via":"exe"}' | tail -1; python load.py ${2:-1} | grep Active
