#!/bin/bash
# do0.sh <piece> [chars]: the piece alone, no heads (at the title; the helpers sent before stay)
d=tasks/notes/pc-2027-01-02-tester-2-s33
{ echo "=== piece $1"; python scripts/play-hands.py do < $d/tools/$1.py; } | tee -a $d/output.txt | cut -c1-${2:-700}
