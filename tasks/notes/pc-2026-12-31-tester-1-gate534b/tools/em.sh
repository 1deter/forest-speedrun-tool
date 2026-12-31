# em.sh <spot id>: the run's cave marks
R="C:/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/config/ForestOverlay/runs"
find "$R" -type d -name "*$1*" | while read d; do for f in "$d"/*.fpk; do [ -f "$f" ] && { echo "FILE $(basename "$f")"; unpack/bin/Release/net8.0/unpack.exe "$f" | grep -E "^(e|began)[|]" | grep -iE "began|cave|rope" | cut -c1-140; }; done; done
