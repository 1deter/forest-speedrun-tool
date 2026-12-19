#!/usr/bin/env bash
# cell.sh <side> <cell> <anchor|none> <first> <last> : one P2 sample a launch, each retried up to 2 times.
# A sample counts when its L2 file is in <out>/<cell>/<side>/.
set -u
REPO="C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/agent-a7b4570c4cd90b1de"
OUT="$LOCALAPPDATA/ForestOverlay/parity-t0614"
side="$1"; cell="$2"; anchor="$3"; first="$4"; last="$5"
extra=""
[ "$side" = "tool" ] && extra="--tool-start menu"
[ "$anchor" != "none" ] && extra="$extra --anchor $anchor"
cd "$REPO" || exit 2
for n in $(seq "$first" "$last"); do
  if ls "$OUT/$cell/$side/"*-P2-s${n}-L2.jsonl >/dev/null 2>&1; then echo "$cell $side s$n: already there"; continue; fi
  for try in 1 2 3; do
    # a failed try's first-load file would stay in the install: clear this sample's leftovers
    rm -f "C:/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/config/ParitySampler/$side/"*-P2a-s${n}-L*.jsonl \
          "C:/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/config/ParitySampler/$side/"*-P2-s${n}-L*.jsonl 2>/dev/null
    echo "$(date +%T) $cell $side s$n try $try"
    python -u scripts/parity-drive.py P2 --side "$side" -n 1 --start "$n" --hold 10 --pre-hold 10 --min-heavies 1 $extra --out "$OUT/$cell" 2>&1 | grep --line-buffered -v "sendinput\|loaded:"
    if ls "$OUT/$cell/$side/"*-P2-s${n}-L2.jsonl >/dev/null 2>&1; then break; fi
    echo "$cell $side s$n try $try FAILED"
    sleep 5
  done
done
echo "$(date +%T) CELLDONE $cell $side"
