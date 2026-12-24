from ob import *
import time
from collections import Counter
put("Floor",CX,CZ+26,11,18,True,9); R("shot b3")
R(probe("Drawn",CX,CZ+26,18,D+"out/dr.txt")); print(Counter((v.root[:34],v.sort) for v in ab.things(open(D+"out/dr.txt",encoding="utf-8").read())).most_common(8))
R("set static:Cheats NoEnemies false","set static:Cheats GodMode false",probe("Stand",CX,CZ-8,0),"set player PlayerStats.Health 100")
m=t.log.mark(); print(said(R("call static:Fp4 Enemy a amount_male=1 650 -689")[0])[:200]); t0=time.time(); n=0
while time.time()-t0<40 and n<2:
    r=R("wait 1","get player PlayerStats.Health","get player PlayerStats.Armor","call static:Fp4 St a"); h=len(re.findall(r"hit-by-enemy",t.log.since(m)))
    if h>n: print("%.0f s"%(time.time()-t0),[b.lines[0][:70] for b in r if b.lines]); n=h; R("shot h%d"%n)
R("set player PlayerStats.Health 100"); print([b.lines[0][:160] for b in R("get player PlayerStats.Health","call static:Fp4 St a","shot h9") if b.lines]); print("\n".join(l[24:200] for l in t.log.since(m).splitlines() if "Game event" in l))
sheet(["b3","h9"]+["h%d"%i for i in range(1,n+1)])
