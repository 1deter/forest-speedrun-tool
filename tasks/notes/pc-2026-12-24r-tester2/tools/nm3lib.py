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
