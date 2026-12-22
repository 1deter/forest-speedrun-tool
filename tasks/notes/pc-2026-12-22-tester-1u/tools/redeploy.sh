# redeploy.sh <worktree>: close, deploy, launch, slot 1
cd "$(dirname "$0")"; python m.py game '{"action":"close"}' | tail -1
powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$PWD/deploy.ps1")" $1 2>&1 | grep -E "Deployed|same|Error\(s\)| error "
bash launch.sh 1 | tail -1
