#!/bin/bash
# look.sh <spot>: what its run file says of thrown things and flames
f=$("$(dirname "$0")/unpack.sh" $1 | tail -1); echo "file $(basename "$f")"; grep -aE '^(o|oe)\|' "$f" | cut -c1-110
echo "op| per thing:"; grep -a '^op|' "$f" | cut -d'|' -f2 | sort -n | uniq -c; echo "os|:"; grep -a '^os|' "$f" | head -12 | cut -c1-90
echo "flame:"; grep -a 'flame' "$f" | cut -c1-130 | head -24
