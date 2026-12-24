"""T-2252 3, second half: own screen red, a short replay, beside the same time without one"""
import sys; sys.argv=["x"]
from c1 import *
f=Path("C:/ForestCopies/t63/s"); ID="e2e-hitC3"; L=Tail(); n=[]; CK=B_+"Blood"
fd=lambda b:(lambda v:(v[2:8] if v[0]=="L" else v[:8],"B "+re.search(r" B ([\d.]+)",v).group(1),(re.search(r"MainCamNew \w+ [\d.]+",v) or [""])[0]))(said(b))
def ready():
    R_("tab close","select "+ID,"restart "+ID,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),"tp 640 95.1 -660 0","wait 1","set static:TheForest.Utils.LocalPlayer Stats.Health 90","set static:TheForest.Utils.LocalPlayer Stats.Thirst 0.1",timeout=60)
TG="call %s %s.ToggleReplayCamera"%(P,M); RED="set static:BleedBehavior BloodAmount 3"
for w in (0,1):
    ready(); a=time.time()
    r=R_(RED,"wait .3",CK,"shot s4_a%d"%w,*([TG,"wait 1"] if w else ["wait 1"]),CK,"shot s4_b%d"%w,*([TG] if w else ["wait .02"]),CK,"wait .1",CK,"shot s4_c%d"%w,"wait 1.5",CK,"wait 3",CK,"shot s4_d%d"%w)
    print("replay" if w else "none",[fd(b) for b in r if b.cmd==CK],on_()); n+=["s4_%s%d"%(k,w) for k in "abcd"]
shots(f,n); logs_(L)
from PIL import Image,ImageDraw
o=Image.new("RGB",(4*480,2*270))
for i,k in enumerate(n): w=Image.open(f/(k+".png")).convert("RGB").resize((480,270)); ImageDraw.Draw(w).text((5,250),k,fill="cyan"); o.paste(w,(i%4*480,i//4*270))
o.save("C:/ForestCopies/t63/s4.jpg",quality=80)
