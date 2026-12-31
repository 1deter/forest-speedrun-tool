# waits for the slot list's question or the round's end: wait-look.sh <output file>
for i in $(seq 1 280); do
  [ -f tests/e2e/reports/hands/look ] && { cat tests/e2e/reports/hands/look; exit; }
  grep -qE "^all the rest|cannot start" "$1" 2>/dev/null && { echo ended; exit; }
  sleep 2
done; echo "still waiting"
