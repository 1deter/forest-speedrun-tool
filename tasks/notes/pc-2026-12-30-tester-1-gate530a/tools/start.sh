cd C:/ForestCopies/t108/h; rm -rf box; (python hands2.py --no-deploy "$@" > hands.txt 2>&1 &)
for i in $(seq 180); do grep -qE "hands ready|cannot start|PROBLEM" hands.txt 2>/dev/null && break; sleep 0.5; done; tail -2 hands.txt | cut -c1-260
