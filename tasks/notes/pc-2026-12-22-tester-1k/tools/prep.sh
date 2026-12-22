# prep.sh <worktree> [-NoPractice]: close, config back + test values, the zz spot with its runs, deploy, launch, slot 1
cd "$(dirname "$0")"; C="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/config/ForestOverlay"
bash reset.sh | tail -1; cp ../keep/zz-t1.txt "$C/segments/"; cp -r ../keep/zzt73 "$C/runs/"
powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$PWD/deploy.ps1")" $1 $2 2>/dev/null | grep -E ' error |same|Deployed'
bash launch.sh 1
