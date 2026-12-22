# prept.sh <worktree> [-NoPractice]: as prep.sh, stops at the title
cd "$(dirname "$0")"; C="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/config/ForestOverlay"
bash reset.sh | tail -4; cp ../keep/zz-t1.txt "$C/segments/"; cp -r ../keep/zzt73 "$C/runs/"
powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$PWD/deploy.ps1")" $1 $2 2>/dev/null | grep -E ' error |same|Deployed|Warn'
python m.py game '{"action":"launch","via":"exe"}' | tail -1
