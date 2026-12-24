"""sgw.py [tag] : WATCH of the last sg run beside its own shots"""
from br import *
f=Path(open("last.txt").read().splitlines()[0]); tag=sys.argv[1] if len(sys.argv)>1 else "rep"
class S_: pass
S=S_(); S.M=G.mod(ab.RECORDER); S.f=f; S.T=None; R=Rec(S,None); at=json.loads((f/"at.json").read_text()); C=S.M+"._clock"
if G.get(P,S.M+"._camOn")!="True": R.do("tab close","call %s %s.ToggleReplayCamera"%(P,S.M),"wait 3")
R.do("set %s %s._camView FirstPerson"%(P,S.M)); print("on",G.get(P,S.M+"._camOn"),G.get(P,C+".Duration"))
only=sys.argv[2].split(",") if len(sys.argv)>2 else None; n=[a for a in at if not only or a[0] in only]
L=[]
for a in n: L+=["set %s %s.Paused true"%(P,C),"set %s %s._camSnap true"%(P,S.M),"set %s %s.T %.4f"%(P,C,a[4][0]+.004),"wait 0.6","shot %s_%s"%(tag,a[0]),"wait 0.1"]
R.do(*L,timeout=200); shots(f,["%s_%s"%(tag,a[0]) for a in n])
from PIL import Image,ImageDraw
def sheet(names,out,w=480,cols=4):
    h=w*9//16; o=Image.new("RGB",(cols*w,-(-len(names)//(cols//2))*h))
    for i,q in enumerate(names):
        for j,p in enumerate(("run",tag)):
            im=Image.open(f/("%s_%s.png"%(p,q))).convert("RGB").resize((w,h)); ImageDraw.Draw(im).text((8,h-16),p+" "+q,fill="yellow",stroke_width=2,stroke_fill="black"); o.paste(im,((i%(cols//2)*2+j)*w,i//(cols//2)*h))
    o.save(f/out,quality=80); print(f/out)
m=[a[0] for a in n]
for k in range(0,len(m),12): sheet(m[k:k+12],"sh_%s_%d.jpg"%(tag,k//12))
for l in open(r"C:\ForestCopies\2\BepInEx\LogOutput.log",encoding="utf-8",errors="replace").read().splitlines()[-600:]:
    if re.search(r"Replay (icons|cards|pause)|Exception|playFMOD",l) and "Bridge #" not in l: print(l.strip()[:400])
