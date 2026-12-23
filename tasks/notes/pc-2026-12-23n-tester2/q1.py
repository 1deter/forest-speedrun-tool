"""18 after a load: build, light, save slot 5 (folder 0), load it"""
from look import *; import pickle
f=folder("q"); A.only=["Fire","SkullLight","Shelter"]
class S: pass
S.f=f; S.T=T=ab.Test(t,f,A); S.M=T.run_module
CH=["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")]
if e2e.in_game(G): e2e.to_title(t)
e2e.load_slot(t,5); G.run(*CH,"tab close"); T.spread(); W_={"fire":"Fire","pit":"FireRockPit","skull":"SkullLight","shelter":"Shelter"}; layout(T,W_); T.spot(); R=Rec(S,None)
import time as _t; pos={}
for a,k in W_.items():
    x,z,w=put(R,a,k); pos[a]=(x,z,w); h=sorted(near("Fire2",x,z,w/2+2),key=lambda q:abs(q[1][0]-x)+abs(q[1][2]-z))
    if h and a in("fire","pit"): R.do("call %s Fire2.Action_LightFire"%h[0][0],"wait 1")
R.do(probe("Stand",T.centre[0],T.centre[1],0),"wait 1"); p=Path(os.environ["USERPROFILE"])/"AppData/LocalLow/SKS/TheForest"
R.do("call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 1.5"); l=G.run("type SaveSlotSelectionScreen 5000 all")[0].lines; print(l[:2])
R.do("call %s SaveSlotSelectionScreen.OnSlotSelection Slot5"%re.search(r"#-?\d+",l[0]).group(0),"wait 4")
for q in p.rglob("Slot5/*"):
    if _t.time()-q.stat().st_mtime<40: print("written",q.relative_to(p))
(f/"pos.json").write_text(json.dumps([pos,T.centre,T.start,T.end])); open("lastq.txt","w").write(str(f))
e2e.to_title(t); e2e.load_slot(t,5); G.run(*CH,"wait 2")
for a,(x,z,w) in pos.items(): print(a,"health",len(near("BuildingHealth",x,z,w/2+2)),"fire2",len(near("Fire2",x,z,w/2+2)))
print(f)
