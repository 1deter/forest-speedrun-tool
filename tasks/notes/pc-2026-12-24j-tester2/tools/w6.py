import sys; MO3=sys.argv[1]; sys.argv=["x"]
from fw import *
from br import put,Rec
from s7 import near
ID="e2e-seen6"; f=Path("C:/ForestCopies/t62/s6"); f.mkdir(exist_ok=True); A.only=["TrapDeadfall","TrapSwingingRock","TrapSpikedWall","RabbitTrap"]
T=ab.Test(t,f,A); L=Tail(); KS=A.only
def stand(x,z,y=0): return [probe("Stand",x,z,y),"wait 1"]
def snd(n): (f/n).write_text(said(R_("call static:ForestOverlay.Game.SoundProbe Report","call static:ForestOverlay.Game.SoundProbe End")[0]))
T.a.at=(640,-660); T.spread(); T.plots={k:v for k,v in T.plots.items() if k in KS}; print(T.plots)
if MO3=="rec":
    fdll(); cheats(); R_("set static:Cheats NoEnemies true"); 
    import fa; fa.PX,fa.PY,fa.PZ=650,95.1,-693; m=fa.begin(ID,0); R_("call static:ForestOverlay.Game.SoundProbe Begin"); at=[]
    for k,(x,z) in T.plots.items(): R_(*stand(x,z-6)); at.append((k,q("Clock"))); R_("axis Vertical 1 1.9","wait 2.1")
    R_("tp 650 95.1 -693 0","wait .5"); at.append(("door",q("Clock"))); R_("axis Vertical 1 .6","wait .8","axis Vertical -1 .6","wait .8")
    # shore: walk the ground towards the pond's middle
    R_("tp 827.7 46 -340 180","wait 1.5"); print("shore",G.pos(),[b.lines for b in G.run("get static:TheForest.Utils.LocalPlayer Buoyancy.InWater")]); at.append(("lake",q("Clock"))); R_("axis Vertical 1 3","wait 3.2","shot w6_lake"); print("in",G.pos(),[b.lines for b in G.run("get static:TheForest.Utils.LocalPlayer Buoyancy.InWater")]); at.append(("end",q("Clock")))
    snd("snd_run.txt"); fa.finish(m); print(at); (f/"at.json").write_text(json.dumps(at)); shots(f,["w6_lake"]); logs2(L)
if MO3=="build":
    R=Rec(type("S",(),{"T":T,"f":f,"M":M}),None)
    for k in T.plots: put(R,k,k); x,z=T.plots[k]; R_(*stand(x-9,z,90),"shot b_"+k); print(k,near("trapTrigger",x,z,8))
    shots(f,["b_"+k for k in T.plots]); R_(*stand(640,-630))
