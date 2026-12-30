S="C:/ForestCopies/t2-532"
n=$(( $(ls $S/box/*.in 2>/dev/null | wc -l) + 1 )); cat > $S/box/t; mv $S/box/t $S/box/$n.in
for i in $(seq 1 ${1:-110}); do [ -f $S/box/$n.out ] && break; sleep 0.5; done; cat $S/box/$n.out 2>/dev/null || { echo "no answer yet: $n"; tail -3 $S/hands.txt; }
