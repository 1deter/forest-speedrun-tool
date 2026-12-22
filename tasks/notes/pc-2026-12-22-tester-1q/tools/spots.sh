# spots.sh: zzfl (Full load start) and zzcp (a checkpoint 15 m out) from zzt119w
cd "$(dirname "$0")"; C="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/config/ForestOverlay"; K=../keep
sed 's/zzt119w/zzfl/; s/zz fight saved/zz fight full/; s/^start /restore  = load\nstart /' $K/zz-t119w.txt > "$C/segments/zz-fl.txt"
sed 's/zzt119w/zzcp/; s/zz fight saved/zz fight cp/; s/^end /check    = zone 120.00 88.00 -735.00 4.00\nsplit    = Mid\nend /' $K/zz-t119w.txt > "$C/segments/zz-cp.txt"
mkdir -p "$C/runs/zzfl"; for r in "$C"/runs/zzt119w/20261222_101519*.run; do sed 's/zzt119w/zzfl/g' "$r" > "$C/runs/zzfl/$(basename "$r")"; done
cp $K/zzt119w.fosave "$C/savestates/segments/zzfl.fosave"; cp $K/zzt119w.fosave "$C/savestates/segments/zzcp.fosave"; cat "$C/segments/zz-cp.txt"
sed 's/zzt119w/zzzn/; s/zz fight saved/zz fight zone/; s/^start .*/start    = zone 140.00 88.00 -760.00 2.00/' $K/zz-t119w.txt > "$C/segments/zz-zn.txt"; cp $K/zzt119w.fosave "$C/savestates/segments/zzzn.fosave"
