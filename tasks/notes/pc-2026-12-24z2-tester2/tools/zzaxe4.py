import sys; sys.argv[1:]=["b"]
from b23 import *
from br import breakit,pieces
def v(q): return (q.error or " ".join(x.split(" = ",1)[-1] for x in q.lines))[:60]
with Session("axe",["LogCabin"]) as S:
    T=S.T; A.reach=90; T.spread(); layout(T,{"c":"LogCabin"}); T.spot(); R=Rec(S,None); x,z=642,-723
    c=min(near("BuildingHealthChunk",x,z,17),key=lambda q:abs(q[1][0]-650.31)+abs(q[1][2]+727.83))[0]
    cu=[re.search(r"#-?\d+",l).group(0) for l in G.run("inspect "+c)[0].lines if " Cube " in l]; rd=["get %s Renderer.enabled"%k for k in cu]
    R.begin(); R.do("call static:TheForest.Utils.LocalPlayer Inventory.Equip 80 false","tp 648.8 104.3 -726.8 90","wait 1.8","set %s BuildingHealthChunk._hp 1"%c); print(G.pos(),"cubes",len(cu),[v(q) for q in R.do(*rd)])
    R.look("ax_0",x,z,17); rr=[]
    breakit(R,"ax",x,z,17,["press Fire1 10","wait .35","get %s BuildingHealthChunk._hp"%c]); print("after",[v(q) for q in G.run("get %s BuildingHealthChunk._collapsed"%c,*rd,errors_ok=True)])
    R.finish(); replay(R,"rep"); T.stop()
    for q in R.at: print(q[0],"white cubes in replay:",sum(u.mesh=="Cube" and "ForestOverlay" in u.root for u in ab.things((R.f/(q[0]+".rep.txt")).read_text(encoding="utf-8"))),"run:",sum(u.mesh=="Cube" for u in ab.things((R.f/(q[0]+".run.txt")).read_text(encoding="utf-8"))))
    print(S.f)
