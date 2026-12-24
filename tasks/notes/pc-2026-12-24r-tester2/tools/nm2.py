from br import *
import z as Q
from z import R,pos,gy,go,spot,since,mark,shot,sheet,near1
M=Q.M; f=folder("nm"); A.only=["LogCabin","Wall"]; A.at=(250,-693); T_=ab.Test(t,f,A)
SP="#255592"; LPS="static:TheForest.Utils.LocalPlayer"
R("tp 215 %.1f -705 0"%(gy(215,-705)+2.4),"wait 5"); T_.spread(); T_.plots={k:T_.plots[k] for k in("Wall","LogCabin")}; print(T_.plots)
R("tp 226 %.1f -712 0"%(gy(226,-712)+2.4),"wait 2"); p=pos()
spot("zzn","%.2f %.2f %.2f 0 0"%p,"%.2f %.2f %.2f 3 60 3"%p,"%.2f %.2f %.2f 2 4 2"%(p[0],p[1]+90,p[2]))
R("set static:Cheats NoEnemies false","set static:Cheats Creative false","select zzn","go zzn","wait 1","tab close"); m=mark(); go(226,-706,8); time.sleep(1.2); print(Q.g(M+"._timer.Status"))
class S: pass
S.f=f; S.T=T_; S.M=M; RR=Rec(S,None)
for a in("Wall","LogCabin"): print(a,put(RR,a,a))
R("tp 226 %.1f -725 180"%(gy(226,-725)+2.4),"wait .5","shot n_b","set static:Cheats GodMode false"); x,y,zz=pos()
def al(): return [q for q in R("type EnemyHealth 60")[0].lines if "#" in q and "nactive" not in q]
def hp(): return float(str(G.get(LPS,"Stats.Health")).split()[0])
def kill():
    for q in al(): h=re.search(r"#-?\d+",q).group(0); print("  kind",q[:70],G.get(h,"enemyType.Type") if "enemyType" else ""); R("set %s EnemyHealth.Health 1"%h,"call %s EnemyHealth.Hit 5"%h)
for a in ("male","baby"):
    R("set %s Stats.Health 100"%LPS,"set static:Cheats GodMode false","call static:Kd1 Spawn amount_%s=1 %.1f %.1f"%(a,x+3,zz-5),"wait 3"); l=al(); print(a,[q[:90] for q in l[:4]],hp()); t0=time.time(); hit=False
    while time.time()-t0<14:
        v=hp()
        if v<99: hit=True; break
        time.sleep(.15)
    R("shot n_"+a,"set %s Stats.Health 100"%LPS,"set static:Cheats GodMode true"); print("  hit",hit,v,"after",round(time.time()-t0,1)); kill(); time.sleep(1.5); print("  left",len(al()),"alive",hp())
R("set static:Cheats GodMode true","set static:Cheats NoEnemies true","tp %.2f %.2f %.2f 0"%(p[0],p[1]+91,p[2]),"wait 1.5"); since(m,"finished|xception|Game event|killed|not recorded")
shot("n_b","n_male","n_baby"); sheet(["n_b","n_male","n_baby"],"nm.jpg",800,2)
