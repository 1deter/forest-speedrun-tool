#!/bin/bash
# crop.sh out.jpg width l,t,r,b pic...   pairs, run left, replay right
cd "$(git rev-parse --show-toplevel)"; R=tests/e2e/reports/round35-20270101-161018; o=$1; w=$2; c=$3; shift 3; a=(); for p in "$@"; do a+=("$R/$p.png@$c"); done
python tasks/notes/pc-2027-01-01-tester-2-t2283/tools/crop.py tasks/notes/pc-2027-01-01-tester-2-551/$o $w "${a[@]}"
