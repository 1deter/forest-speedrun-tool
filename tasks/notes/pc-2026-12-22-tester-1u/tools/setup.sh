D="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/config/ForestOverlay"; mkdir -p "$D/runs"
sed 's/zzpan/zzl/;s/zz pan[a-z]*/zz light/' ../keep/zz-pan.txt > "$D/segments/zz-l.txt"; cp ../keep/zzpan.fosave "$D/savestates/segments/zzl.fosave"
for i in cab bm t119w; do cp ../keep/zz-$i.txt "$D/segments/"; done; for i in zzcab zzt119w; do cp ../keep/$i.fosave "$D/savestates/segments/"; done
