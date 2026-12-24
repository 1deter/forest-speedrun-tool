from br import *
import z as Q
from z import R,pos,gy,go,since,mark,shot,sheet
M=Q.M; LPS="static:TheForest.Utils.LocalPlayer"; m=mark(); p=(226.0,gy(226,-712)+2.4,-712.0)
def hp(): return float(str(G.get(LPS,"Stats.Health")).split()[0])
def al(r=60): return [q for q in R("type EnemyHealth %d"%r)[0].lines if "#" in q and "nactive" not in q]
def kinds():
    o=[]
    for q in [l for l in R("type enemyType 90")[0].lines if "#" in l and "nactive" not in l][:12]: o.append((q[8:62],str(G.get(re.search(r"#-?\d+",q).group(0),"enemyType.Type"))))
    return o
def kill(w):
    for q in al():
        if w in q: h=re.search(r"#-?\d+",q).group(0); R("set %s EnemyHealth.Health 1"%h,"call %s EnemyHealth.Hit 5"%h); print("  killed",q[:80])
print(Q.g(M+"._timer.Status"),hp(),pos()); print(*kinds(),sep="\n"); kill("mutant_male"); time.sleep(1)
R("tp 226 %.1f -725 180"%(gy(226,-725)+2.4),"set %s Stats.Health 100"%LPS,"wait .3"); x,y,zz=pos()
R("call static:Kd1 Spawn amount_baby=1 %.1f %.1f"%(x+2,zz-3),"wait 2","set %s Stats.Health 100"%LPS,"set static:Cheats GodMode false"); t0=time.time(); hit=False
while time.time()-t0<12:
    v=hp()
    if v<99: hit=True; break
    time.sleep(.1)
R("set static:Cheats GodMode true","shot n_baby","set %s Stats.Health 100"%LPS); print("baby hit",hit,v,round(time.time()-t0,1)); print(*[q[:100] for q in al(25)],sep="\n"); print(*kinds(),sep="\n"); kill("baby"); time.sleep(1.5)
R("set static:Cheats NoEnemies true","tp %.2f %.2f %.2f 0"%(p[0],p[1]+91,p[2]),"wait 1.5"); since(m,"finished|xception|Game event|killed|not recorded"); shot("n_b","n_male","n_baby"); sheet(["n_b","n_male","n_baby"],"nm.jpg",800,2)
