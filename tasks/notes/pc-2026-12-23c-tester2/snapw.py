"""snapw.py <name> <mode none|375> [wait]: Snap, WATCH fB, ESC, Snap"""
from R import *
import sys
S="s-28a000000008"; O="C:/ForestCopies/t45/out/"; n,m=sys.argv[1:3]; j=json.load(open("../out/fB.json")); f=j["f"] if os.path.exists(j["f"]) else j["f"]+".fpk"
say(["tp 650 95.1 -693 270 0","wait 2","~Far Snap %s%s_0.txt"%(O,n),"~Rep Watch %s %s"%(f.replace("\\","/"),S),"wait 1"]+(["~Far On %sfar_%s.txt %s"%(O,n,m),"~Far LocFollow true"] if m!="none" else [])+["wait 63"]+(["~Far Off"] if m!="none" else [])+["~Rep Stop","wait .5"]+(["call static:RD%sFar Free"%N,"tp 650 95.1 -693 270 0"] if m!="none" else [])+["wait 3","~Far Snap %s%s_1.txt"%(O,n),"player","shot %s_e"%n],250,110)
