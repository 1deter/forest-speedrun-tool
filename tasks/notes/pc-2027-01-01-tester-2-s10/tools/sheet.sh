#!/bin/bash
# sheet.sh out.jpg moment ...: the run left, the replay right
R=$(ls -d tests/e2e/reports/round35-2027* | tail -1); o=$1; shift; A=(); for n in "$@"; do A+=("$R/run-$n.png" "$R/rep-$n.png"); done
python "$(dirname "$0")/crop.py" "$R/$o" 640 "${A[@]}"; echo "$R/$o"
