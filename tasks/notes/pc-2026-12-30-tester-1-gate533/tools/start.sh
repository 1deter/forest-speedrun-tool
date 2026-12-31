. C:/ForestCopies/t118/h/env.sh
cd C:/ForestCopies/t118/h; rm -rf box; rm -f pics/slots.jpg; (python -u hands.py "$@" > hands.txt 2>&1 &)
for i in $(seq 120); do [ -f pics/slots.jpg ] && break; grep -qE "cannot start|PROBLEM" hands.txt 2>/dev/null && break; sleep 0.5; done; ls pics/slots.jpg; tail -1 hands.txt | cut -c1-200
