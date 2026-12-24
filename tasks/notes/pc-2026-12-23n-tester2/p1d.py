"""step 8 by eye at night, 11 WATCH time on/off"""
from look import *
f=folder("p1d"); A.only=["Fire"]
class S: pass
S.f=f; S.T=T=ab.Test(t,f,A); S.M=T.run_module
G.run(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")],"tab close","call %s %s._timer.SelectComparison Best"%(P,S.M))
r=G.run("get static:TheForest.Utils.Scene Atmosphere.TimeOfDay","set static:TheForest.Utils.Scene Atmosphere.TimeOfDay 130","wait 1",errors_ok=True); print([b.error or b.lines for b in r])
T.spread(); W_={"pit":"FireRockPit","fire":"Fire"}; layout(T,W_); T.spot(); R=Rec(S,None); R.begin()
for a,k in W_.items():
    x,z,w=put(R,a,k); R.do(probe("Stand",x,z+3.5,180),"wait .7",*(['axis "Mouse Y" -1 0.07'] if a=="pit" else []),"wait .5"); R.look(a+"_unlit",x,z,6)
    h=sorted(near("Fire2",x,z,w/2+2),key=lambda q:abs(q[1][0]-x)+abs(q[1][2]-z)); R.do("call %s Fire2.Action_LightFire"%h[0][0]); R.look(a+"_l1",x,z,6,after=1.5); R.look(a+"_l3",x,z,6,after=1)
R.finish()
for a in W_:
    q=[q for q in R.at if q[0]==a+"_l1"][0]; print("run",[t_.mesh for t_ in ab.things((f/(a+"_l1.run.txt")).read_text(encoding="utf-8")) if t_.sort in("particles","light")]); tell(play(R,q[4][0]-1.8,q[1],q[2],q[3],3,.7,"lit_"+a)[1:2]); sheet(R,"lit_"+a,3,cols=3,w=640)
from PIL import Image
o=Image.new("RGB",(1920,1440))
for i,a in enumerate(W_):
    for j,n in enumerate(("unlit","l1","l3")): o.paste(Image.open(f/("run_%s_%s.png"%(a,n))).convert("RGB").resize((640,360)),(j*640,i*720))
    o.paste(Image.open(f/("play_lit_%s.jpg"%a)),(0,i*720+360))
o.save("../p1d.jpg",quality=80)
tg="call %s %s.ToggleReplayCamera"%(P,S.M); FT="static:ForestOverlay.Game.FrameTimer"; cfg="%s._replayBuildingSceneCfg.Value"%S.M
G.run(tg,"wait 1","set %s SpikeMs 15"%FT)
for v in ("true","false")*3:
    r=G.run("set %s %s %s"%(P,cfg,v),"wait .5","call %s Spikes"%FT,tg,"wait 1.5","call %s Spikes"%FT,"shot w_"+v,tg,"wait .8"); print("WATCH buildings",v,said(r[5])[:200])
G.run("set %s %s true"%(P,cfg),"set %s SpikeMs 25"%FT)
import glob; q=sorted((e2e.CONFIG).rglob("*e2e-blueprints*"),key=lambda p:p.stat().st_mtime)[-3:]; print([(p.name,p.stat().st_size) for p in q])
logs(); print(f)
