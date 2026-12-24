from ob import *
M="OverlayPlugin._host._modules[practicerun]"; C=M+"._clock"
for T in ("3","7.5","14"):
    p=D+"out/dr_%s.txt"%T; R("set %s %s._camSnap true"%(P,M),"set %s %s.T %s"%(P,C,T),"set %s %s.Paused true"%(P,C),"wait .7",probe("Drawn",643,-690,16,p))
    l=ab.things(Path(p).read_text(encoding="utf-8")); from collections import Counter
    print(T,len(l)); 
    for (k,n) in Counter((q.root[:44],q.sort) for q in l).most_common(14):
        q=[z for z in l if z.root[:44]==k[0] and z.sort==k[1]][0]; print("   ",n,k,q.mesh,[round(v,1) for v in q.p])
print(R("type WallChunkArchitect 5000 max=6")[0].lines); print(R("type WallArchitect 5000 max=6")[0].lines)
