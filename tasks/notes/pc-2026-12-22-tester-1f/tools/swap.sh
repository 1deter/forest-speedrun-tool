# swap.sh <worktree> [-NoPractice]: close, deploy, launch, load slot 1
cd "$(dirname "$0")"; python m.py game '{"action":"close"}' | tail -1
powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$PWD/deploy.ps1")" $1 $2 2>/dev/null | grep -E ' error |same|Deployed'
bash launch.sh 1
