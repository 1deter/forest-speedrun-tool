#!/bin/bash
# chain.sh <piece that runs> <next> ...: each next piece once the one before has said its words
cd "$(dirname "$0")"; w=$1; shift
for i in $(seq 120); do [ "$(sed -n "/=== piece $w\$/,\$p" ../output.txt | wc -l)" -gt 2 ] && break; sleep 2; done; sleep 2
for p in "$@"; do ./do.sh $p >/dev/null; done
