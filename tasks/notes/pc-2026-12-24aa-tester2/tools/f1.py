import sys; sys.argv[1:]=["b"]
from b27 import *
from b1 import blood,errs,H
import o_en, json
WANT={"f1":"Fire","sh":"LeafShelter"}
with Session("f1",sorted(set(WANT.values()))) as S:
    T=S.T; T.spread(); layout(T,WANT); A=H("TheForestAtmosphere"); W=H("WeatherSystem"); PF=H("TheForest.Utils.Prefabs")
    errs(G.run("set %s._holdCam.Value false"%"BepInEx_Manager OverlayPlugin._host._modules[gamefixes]","press AltFire 5","wait .3","press Lighter 5","call %s WeatherSystem.TurnOff"%W,"set %s TheForestAtmosphere.TimeOfDay 40"%A,errors_ok=True))
    T.spot(); R=Rec(S,None); m=t.log.mark(); R.begin()
    put(R,"f1","Fire"); x,z=T.plots["f1"]; print("fire at",x,z,"yaw 0")
    R.do(probe("Stand",x,z-4,0),"wait .7"); h=near("Fire2",x,z,4); R.do("call %s Fire2.Action_LightFire"%h[0][0],"wait 4"); R.look("lit",x,z,8)
    R.do(*blood(0,2.2,3,PF)); R.look("blood",x,z,8,after=.12)
    sx,sz=T.plots["sh"]; R.do(probe("Stand",sx,sz-8,0),"wait .5",probe("Make","LeafShelter"),"wait .6",probe("Aim",sx,sz,4),"wait .4"); R.look("ghost",sx,sz,8); R.do(probe("Place"),"wait 1"); R.look("placed",sx,sz,8)
    y=G.pos()[1]; R.do("set static:Cheats NoEnemies false",probe("Stand",x,z-9,0),"wait .3"); o_en.enemy(x+1.5,y+.3,z-3); R.do("wait 1.2")
    e=near("EnemyHealth",x,z,25); print("enemies",e)
    if e: R.do("call %s EnemyHealth.Burn"%e[0][0])
    for i in range(3): R.look("burn%d"%i,x,z,14,after=1)
    R.do(*blood(0,2.0,3,PF)); R.look("blood2",x,z,8,after=.12)
    R.do("call %s WeatherSystem.TurnOn Heavy"%W,"wait 5"); R.look("rain",x,z,14)
    R.do("press Inventory 5","wait 1.2"); R.look("bag",x,z,8); R.do("press Inventory 5","wait .8")
    R.do("press Esc 5","wait 1.2"); R.look("esc",x,z,8); R.do("press Esc 5","wait 1"); R.look("after",x,z,14)
    print("animals",[l[:110] for l in G.run("type animalHealth 60 max=6",errors_ok=True)[0].lines])
    R.do("set static:Cheats NoEnemies true"); R.finish(); open("last.txt","w").write(str(S.f)); print(S.f)
    print("\n".join(l[25:260] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("Replay|xception|ctor|finished",l))[-2500:])
