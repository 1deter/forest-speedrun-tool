# do.sh out piece...: hands the pieces over as one; gives up when the hands are gone
T=C:/ForestCopies/t130; out=$1; shift; cat "$@" | python scripts/play-hands.py do > $T/out/$out.txt 2>&1 & p=$!
while kill -0 $p 2>/dev/null; do sleep 0.5; if grep -q '^exit' $T/logs/hands.txt; then kill $p; echo HANDS GONE; tail -4 $T/logs/hands.txt; break; fi; done
cut -c1-${W:-900} $T/out/$out.txt
