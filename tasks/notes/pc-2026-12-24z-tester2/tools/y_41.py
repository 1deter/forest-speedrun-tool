"""T-1588 41: which script switches a wall"""
import sys; sys.argv[1:]=["b"]
from b23 import *
K={"w":"WallEx","d":"WallDefensive","c":"LogCabin"}
with Session("y41",list(K.values())) as S:
    T=S.T; T.spread(); layout(T,K); R=Rec(S,None)
    for a,k in K.items():
        x,z,w=put(R,a,k); R.do(probe("Stand",x,z-w/2-5,0),"wait .6")
        for c in ("WallChunkLods","LOD_GroupToggle","LOD_SimpleToggle","WallChunkArchitect","WallDefensiveChunkArchitect","LogCabinArchitect","BuildingHealthChunk","BuildingHealth"):
            l=near(c,x,z,w/2+2)
            if l: print(k,c,len(l),l[0],flush=True)
            if l and "L" in c[:9] and c in("WallChunkLods","LOD_GroupToggle","LOD_SimpleToggle"): print("\n".join(q[:170] for q in R.do("fields %s %s"%(l[0][0],c))[0].lines[:24]))
        h=near("BuildingHealth",x,z,w/2+2) 
        if h:
            for D_,tag in ((5,"near"),(80,"far")):
                R.do(probe("Stand",x,z-w/2-D_,0),"wait 1.5"); print("  --",k,tag); print("\n".join(q[:150] for q in R.do("inspect "+h[0][0])[0].lines[:26]))
    print(S.f)
