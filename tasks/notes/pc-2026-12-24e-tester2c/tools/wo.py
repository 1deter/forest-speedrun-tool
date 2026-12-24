"""wo.py: watch the official run back (a saved attempt, as the times list does)"""
from br import *; from r2b import *
import lib
from PIL import Image,ImageDraw
M="OverlayPlugin._host._modules[practicerun]"; C=M+"._clock"; F="C:/ForestCopies/2/BepInEx/config/ForestOverlay/runs/newgame-e2e-new-game/20261224_062819_180.558.run.fpk"
m=t.log.mark()
if G.get(P,M+"._camOn")!="True":
    r=R_("tab close","call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t56/probe5/out/Hw5.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call static:Hw5 Watch %s"%F); print(r[-1].lines[:2],r[-1].error)
for _ in range(12):
    if G.get(P,M+"._camOn")=="True": break
    time.sleep(.3)
else: sys.exit("WATCH not on")
to=lambda T:["set %s %s._camSnap true"%(P,M),"set %s %s.T %.3f"%(P,C,T),"set %s %s.Paused true"%(P,C),"wait .5"]
L=[("walk",float(sys.argv[1]))]; n=[]
for i,a in enumerate(sys.argv[1:]):
    k="wo%d"%i; R_(*to(float(a)),"shot "+k); n.append((k,a))
shots(Path("C:/ForestCopies/t56"),[k for k,_ in n]); c=3; w=640; h_=360
S=Image.new("RGB",(c*w,-(-len(n)//c)*h_))
for i,(k,a) in enumerate(n):
    im=Image.open("../%s.png"%k).convert("RGB").resize((w,h_),Image.LANCZOS); ImageDraw.Draw(im).text((250,45),a,fill="yellow"); S.paste(im,((i%c)*w,(i//c)*h_))
S.save("../wo.jpg",quality=85)
print("\n".join(l[25:260] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("Replay|xception|atch|currentScheme",l))[-2000:])
