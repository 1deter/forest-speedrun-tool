import sys; sys.argv[1:]=["b"]
from b23 import *
def v(q): return (q.error or " ".join(x.split(" = ",1)[-1] for x in q.lines))[:120]
K={"w":"Wall","x":"WallEx"}
with Session("z41",list(K.values())) as S:
    T=S.T; T.spread(); layout(T,K); R=Rec(S,None)
    for a,k in K.items():
        x,z,w=put(R,a,k); G.run(probe("Stand",x,z-w/2-5,0),"wait .6","shot w_"+a); print("==",k,(round(x),round(z)),w)
        for c in ("WallChunkLods","LOD_GroupToggle","LOD_SimpleToggle","WallChunkArchitect","WallExArchitect","BuildingHealth","BuildingHealthChunk"):
            l=near(c,x,z,w/2+3)
            if not l: continue
            h=l[0][0]; print(c,len(l),l[0],v(G.run("get %s Transform.name"%h)[0]),v(G.run("get %s Transform.root.name"%h)[0]),flush=True)
            if c in("WallChunkLods","LOD_SimpleToggle"): print("\n".join(q[:150] for q in G.run("fields %s %s"%(h,c))[0].lines[:22]))
            if c=="LOD_GroupToggle":
                for d in (6,60,125):
                    print("  at",d,[v(q) for q in G.run(probe("Stand",x,z-d,0),"wait 1.7","get %s %s._currentVisibility"%(h,c),*["get %s %s._levels[%d].%s"%(h,c,i,p) for i in (0,1) for p in("VisibleDistance","Renderers.Length","Renderers[0].name","Renderers[0].enabled")],errors_ok=True)[2:]])
                G.run(probe("Stand",x,z-w/2-5,0),"wait .5")
    shots(S.f,["w_w","w_x"]); print(S.f)
