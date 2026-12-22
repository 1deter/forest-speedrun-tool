from pt import *
import mk,act,shutil
exec(open("t119.py").read().split("def cluster")[1].join(["def cluster",""]).split("if at==")[0])
c=cluster(); R(["tp %.1f %.1f %.1f"%(c[0]+6,c[1]+3,c[2]),"wait 2"]); print(P(),act.cannibals()[-60:]); 
D=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay"
x=[float(v) for v in P().strip("()").split(",")]
i=mk.mk("zzw",[],None); shutil.copy(D+r"\savestates\segments\%s.fosave"%i,r"..\keep\zzt119w.fosave")
open(r"..\keep\zz-t119w.txt","w").write("[segment]\nid       = zzt119w\nname     = zz fight saved\ncategory = zz\nspawn    = %.2f %.2f %.2f 180.00 0.00\nstart    = event first-input\nend      = zone 428.00 78.48 -4.00 4.00\nsplit    = Finish\n"%tuple(x))
S("cap",w=900)
