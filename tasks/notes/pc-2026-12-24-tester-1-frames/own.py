import os,sys
sys.argv=["x","0","0"]
import proxy2 as p
R=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\runs"
for c in("any","all-story-items","bathrobe"):
    t=p.C[c][2]; d=os.path.join(R,"newgame-"+c); assert not os.path.exists(d); os.makedirs(d); sp=[x/1000. for x in p.splits(t,c+"me")]
    open(os.path.join(d,"20261218_190000_%.3f.run"%(t/1000.)),"w",newline="\n").write("anchor|newgame-%s\nrecorded|2026-12-18T19:00:00.0000000Z\nduration|%.3f\nsplits|%s\ns|0|0|0|0|0\ns|%.3f|1|0|1|0\n"%(c,t/1000.,"|".join("%.3f"%x for x in sp),t/1000.))
    print(d)
