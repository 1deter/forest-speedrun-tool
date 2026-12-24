import sys; sys.argv[1:]=["b"]
from b23 import *
def v(q): return (q.error or " ".join(x.split(" = ",1)[-1] for x in q.lines))[:120]
with Session("raft",["Raft"]) as S:
    T=S.T; T.spread(); layout(T,{"r":"Raft"}); T.spot(); R=Rec(S,None); x,z,w=put(R,"r","Raft"); print("AT",x,z,w)
    b=near("BuildingHealth",x,z,w/2+3); print("raft",b[:3]); y=(b[0][1][1] if b else G.pos()[1])
    G.run("tp %.2f %.2f %.2f 0"%(x,y+2.2,z-2),"wait 1.2","shot r0"); print("on it",G.pos())
    for kind in ("SnackHolder","ArmorMannequin"):
        dz=0 if kind[0]=="S" else 2
        for q in G.run("tp %.2f %.2f %.2f 0"%(x,y+2.2,z-2+dz-1),"wait .8",probe("Make",kind),"wait .6",probe("Aim",x,z+dz,3),"wait .3",probe("Place"),"wait .8",probe("Build",x,z+dz,2.5),"wait 1.2","shot r_"+kind[:2],errors_ok=True):
            if q.error or "BuildProbe" in q.cmd: print("  ",q.cmd.split("BuildProbe")[-1][:40],v(q)[:160])
    for h,p in near("BuildingHealth",x,z,w/2+3): print(h,p,v(G.run("get %s Transform.name"%h)[0]),"root",v(G.run("get %s Transform.root.name"%h)[0]))
    shots(S.f,["r0","r_Sn","r_Ar"]); sheet_=S.f
    from PIL import Image
    o=Image.new("RGB",(1440,270)); [o.paste(Image.open(S.f/(n+".png")).convert("RGB").resize((480,270)),(i*480,0)) for i,n in enumerate(("r0","r_Sn","r_Ar"))]; o.save("C:/ForestCopies/t75/shots/raft.jpg"); print(S.f)
