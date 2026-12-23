from s18 import *
f=Path(open("lastq.txt").read()); pos,c,_,_=json.loads((f/"pos.json").read_text()); R=attach(f); at={q[0]:q for q in R.at}
fl=lambda l:(sum(u.sort=="particles" and "Fire" in u.mesh for u in l),sum(u.sort=="light" for u in l))
for a in("fire","pit"): print(a,"run",[("%+.2f"%(at["%s_%d"%(a,k)][4][0]-at[a+"_0"][4][0]),fl(ab.things((f/("%s_%d.run.txt"%(a,k))).read_text(encoding="utf-8")))) for k in range(8)])
def go(tag,lead,n,gap):
    for a in("fire","pit"):
        q=at[a+"_0"]; s=play(R,q[4][0]-lead,q[1],q[2],q[3],n,gap,tag+a,False); print(tag,a,[("%+.2f"%(cl-q[4][0]),fl(l)) for cl,l in s])
watch(R); go("own2",.3,9,.02); T=lambda:G.run("call %s %s.ToggleReplayCamera"%(P,R.S.M),"wait 1"); T()
for a in("fire","pit"):
    x,z,w=pos[a]; R.do(probe("Stand",x,z+6,180),"wait .5",*collapse(R,x,z,w/2+2),"wait .5")
G.run("wait 3"); print("standing",[len(near("BuildingHealth",pos[a][0],pos[a][1],3)) for a in("fire","pit")])
R.do(probe("Stand",c[0],c[1],0),"wait 1"); watch(R); go("gone2",4.5,6,.6)
q=at["fire_before"]; s=play(R,q[4][0]-1,q[1],q[2],q[3],2,.6,"gf"); shots
import shutil
from PIL import Image
o=Image.new("RGB",(1920,540)); 
for i,p in enumerate((f/"run_fire_before.png",f/"gf01.png")): o.paste(Image.open(p).convert("RGB").resize((960,540)),(i*960,0))
o.save("../gf.jpg"); T(); print("camera",G.get(P,R.S.M+"._camOn"))
