# look.sh <output> <seconds>: until the slot list's question is there (or the round is over); a small copy of its picture
sleep 6
[ -f "$1" ] || { echo "$1 was never started"; exit 1; }
for i in $(seq 1 $2); do [ -f tests/e2e/reports/hands/look ] && break; grep -aqE "cannot start|all the rest" "$1" && break; sleep 1; done
ls -l --time-sync tests/e2e/reports/hands 2>/dev/null; tail -n 1 "$1" | cut -c1-200; date; stat -c '%y %n' tests/e2e/reports/hands/*
python -c "
from PIL import Image
i=Image.open('tests/e2e/reports/hands/slots-1.png').convert('RGB');i.resize((960,540)).save('tasks/notes/pc-2026-12-31-tester-2-abc/slots-now.jpg')"
