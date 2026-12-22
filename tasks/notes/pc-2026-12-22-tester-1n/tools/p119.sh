# p119.sh <worktree> <RecordActors> [extra cfg]: close, test config, the zzt119 spots, deploy, launch, slot 1
cd "$(dirname "$0")"; C="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/config/ForestOverlay"
bash reset.sh | tail -3; cp ../keep/zz-t119.txt ../keep/zz-t119w.txt "$C/segments/"; cp -r ../keep/zzt119w ../keep/zzt119 "$C/runs/"; mkdir -p "$C/savestates/segments"; cp ../keep/zzt119w.fosave "$C/savestates/segments/"
W=$1; A=$2; shift 2
powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$PWD/deploy.ps1")" $W 2>/dev/null | grep -E ' error |same|Deployed'
python cfgadd.py Runs RecordActors=$A; python cfgadd.py Diagnostics "GameProfilerExtra=overlay::SampleActors, overlay::Look"; [ -n "$1" ] && python fs.py "$@"
bash launch.sh 1
