#!/bin/bash
# x.sh N : hands the stdin over as step N and waits for its answer
D=$(dirname "$0")/box; cat > $D/$1.t; mv $D/$1.t $D/$1.in
for i in $(seq 1 1100); do [ -f $D/$1.out ] && { cat $D/$1.out; exit; }; sleep 0.5; done; echo "no answer yet"; cat $D/$1.tmp
