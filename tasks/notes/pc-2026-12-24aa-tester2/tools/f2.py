import sys; sys.argv[1:]=["b"]
from b27 import *
from b1 import blood,errs,H
import ob
F="call static:Fp4 "
def q(l): return said(G.run(F+l,errors_ok=True)[0])
with Session("f2",["Fire"]) as S:
    T=S.T; T.spread(); layout(T,{"f1":"Fire"}); A=H("TheForestAtmosphere"); W=H("WeatherSystem"); ob.dlls()
    G.run("set %s TheForestAtmosphere.TimeOfDay 80"%A,"set static:Cheats NoEnemies false","call %s WeatherSystem.TurnOn Heavy"%W,errors_ok=True)
    X,Z=650,-693
    T.spot(); R=Rec(S,None); m=t.log.mark(); R.begin(); R.do(probe("Stand",X,Z,0),"wait .4")
    print(q("Enemy a amount_male=1 %d %d"%(X,Z+6))); 
    for _ in range(12):
        v=q("Hp a 100000")
        if "FAIL" not in v: break
        time.sleep(.2)
    print(v,"|",q("Animal r rabbitGo %d %d"%(X-2,Z+4)),"|",q("Animal l lizardGo %d %d"%(X+2,Z+4)))
    q("Place a %d %d"%(X,Z+4)); R.do("wait .3"); print("burn",q("Burn a")); R.do("wait 1"); R.look("burnA",X,Z+4,8); q("Place a %d %d"%(X,Z+4)); R.look("burnB",X,Z+4,8,after=1)
    R.do("press AltFire 5","call player TheForest.Items.Inventory.PlayerInventory.Equip 80 false","wait 1.5"); q("Place a %d %s"%(X,Z+1.7)); R.do("press Fire1 10")
    for k in range(4): R.look("hit%d"%k,X,Z+2,6,after=.18)
    print(q("Flames")[:200]); q("Kill a"); 
    for k in range(3): R.look("dead%d"%k,X,Z+3,6,after=.9)
    print("animals",[l[:90] for l in G.run("type animalHealth 40 max=6",errors_ok=True)[0].lines])
    R.finish(); open("last.txt","w").write(str(S.f)); G.run("set static:Cheats NoEnemies true")
    print("\n".join(l[25:260] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("Replay actors|xception|finished|burn",l))[-1500:])
