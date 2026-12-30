# swap.sh old|new : ends the hands start, puts those files in, starts again
cd C:/ForestCopies/t106/h; echo end | bash do.sh 1 >/dev/null
for i in $(seq 60); do grep -q "all the rest" hands.txt && break; sleep 0.5; done; sed -n '/^over/,$p' hands.txt | grep -v "window size" | cut -c1-200
tasklist | grep -qi theforest.exe && { echo STILL OPEN; exit 1; }
P="C:/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/plugins"; cp C:/ForestCopies/t106/$1/*.dll "$P/"; md5sum "$P/ForestOverlay.dll" | cut -c1-33; bash start.sh
