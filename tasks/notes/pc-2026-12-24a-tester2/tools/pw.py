"""pw.py <tag> [reload] : WATCH of the pm run"""
from br import *
f,sp=open("lastpm.txt").read().split("\n"); f=Path(f); tag=sys.argv[1]; at=json.loads((f/"at.json").read_text()); ab.SPOT=sp
class S_: pass
S=S_(); S.T=None; S.f=f; S.M=G.mod(ab.RECORDER); R=Rec(S,None); 
if "reload" in sys.argv: e2e.to_title(t); e2e.load_slot(t,5); S.M=G.mod(ab.RECORDER)
C=S.M+"._clock"; lg=r"C:\ForestCopies\2\BepInEx\LogOutput.log"; n0=len(open(lg,"rb").read())
G.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true","tab close","select "+sp,"go "+sp,"wait 2",probe("Stand",650,-708,0),"wait 1")
R.do("call %s %s.ToggleReplayCamera"%(P,S.M),"wait 3","set %s %s._camView FirstPerson"%(P,S.M)); print("on",G.get(P,S.M+"._camOn"),G.get(P,C+".Duration"))
L=[]
for n,c in at: L+=["set %s %s.Paused true"%(P,C),"set %s %s._camSnap true"%(P,S.M),"set %s %s.T %.4f"%(P,C,c+.004),"wait .6","shot %s_%s"%(tag,n),"wait .1"]
R.do(*L,timeout=100); shots(f,["%s_%s"%(tag,a[0]) for a in at])
from PIL import Image,ImageDraw
w,h=640,360
for k in range(0,len(at),6):
    q=at[k:k+6]; o=Image.new("RGB",(3*2*w//2*1,0+len(q)*h//1)) if 0 else Image.new("RGB",(4*w,-(-len(q)//2)*h))
    for i,(n,_) in enumerate(q):
        for j,p in enumerate(("run",tag)):
            im=Image.open(f/("%s_%s.png"%(p,n))).convert("RGB").resize((w,h),Image.LANCZOS); ImageDraw.Draw(im).text((w-90,8),p+" "+n,fill="yellow"); o.paste(im,((i%2*2+j)*w,i//2*h))
    o.save(f/("%s_%d.jpg"%(tag,k//6)),quality=82); print(f/("%s_%d.jpg"%(tag,k//6)))
for l in open(lg,"rb").read()[n0:].decode("utf-8","replace").splitlines():
    if re.search(r"Replay (icons|cards|pause|camera)|hitch|Exception|playFMOD|not in the game|were not found|Can't remove|\[Error|\[Warn",l) and "Bridge #" not in l: print(l.strip()[:330])
