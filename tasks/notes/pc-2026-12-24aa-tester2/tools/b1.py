import sys,math
from ob import *
import ob
O="C:/ForestCopies/t80/shots/"
def grid(names,out,cols=3,w=640):
    from PIL import Image,ImageDraw
    shots(Path(O),names); h=w*9//16; S=Image.new("RGB",(w*cols,h*((len(names)+cols-1)//cols)))
    for i,n in enumerate(names):
        im=Image.open(O+n+".png").convert("RGB").resize((w,h)); ImageDraw.Draw(im).text((w//2,4),n,fill="red"); S.paste(im,(i%cols*w,i//cols*h))
    S.save(O+out,quality=85)
def H(ty,r=9000): return re.search(r"#-?\d+",R("type %s %d all"%(ty,r))[0].lines[0]).group(0)
def errs(bs):
    for b in bs:
        if b.error: print("ERR",b.cmd[:80],b.error[:200])
    return bs
def blood(yaw,dist=2.2,n=3,h=None):
    r=math.radians(yaw); c=[float(q) for q in re.findall(r"-?\d+\.?\d*",R("get camera Transform.position")[0].lines[0].split("=")[1])[:3]]
    at="%.2f,%.2f,%.2f"%(c[0]+dist*math.sin(r),c[1]+.1,c[2]+dist*math.cos(r)); return ["call %s Prefabs.SpawnBloodHitPS %d %s 0,0,0"%(h or H("TheForest.Utils.Prefabs"),k%2,at) for k in range(n)]
if __name__=="__main__":
    A=H("TheForestAtmosphere"); W=H("WeatherSystem"); m=t.log.mark()
    errs(R("tab close","set %s TheForestAtmosphere.TimeOfDay 300"%A,"set static:Cheats GodMode true","set static:Cheats NoEnemies true",probe("Stand",652,-690,0),"wait 1.5"))
    errs(R(*blood(0),"wait .12","set static:UnityEngine.Time timeScale 0","shot b_blood","wait .1","set static:UnityEngine.Time timeScale 1","wait 1"))
    errs(R("press Lighter 5","wait 2.5","shot b_light","wait .2")) 
    errs(R(probe("Make","LeafShelter"),"wait 1.2","shot b_ghost","wait .2"))
    errs(R(probe("Stand",652,-690,0),"call %s WeatherSystem.TurnOn Heavy"%W,"wait 5","shot b_rain"))
    grid(["b_blood","b_light","b_ghost","b_rain"],"b1.jpg",2,800)
    print("\n".join(l[25:220] for l in t.log.since(m).splitlines() if "Bridge #" not in l)[-1200:])
