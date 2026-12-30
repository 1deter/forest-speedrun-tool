cd C:/ForestCopies/t118/h; touch box/OK1
for i in $(seq 100); do grep -qE "hands ready|cannot start|PROBLEM" hands.txt && break; sleep 0.5; done; tail -1 hands.txt | cut -c1-200
