#!/bin/bash
# w.sh <background output file>: waits up to 50 s for the piece's answer
for i in $(seq 25); do [ "$(wc -l < "$1")" -gt 1 ] && break; sleep 2; done; cat "$1"
