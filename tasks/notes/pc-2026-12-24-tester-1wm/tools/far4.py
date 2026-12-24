"""T-2500 step 4: buildings from 100 and 150 m, run against replay"""
import sys; KD=dict(a.split("=") for a in sys.argv[1:]); sys.argv[1:]=["b"]
from b23 import *
with Session("far4",sorted(set(KD.values()))) as S:
    T=S.T; A.reach=int(os.environ.get('REACH','240')); T.spread(); layout(T,KD); T.spot(); R=Rec(S,None); pl={a:put(R,a,k) for a,k in KD.items() if a in T.plots}
    for a,(x,z,w) in pl.items():
        for h,p in near("Fire2",x,z,w/2+2): R.do("call %s Fire2.Action_LightFire"%h); print(a,"lit",h)
    for a,(x,z,w) in pl.items():
        o={}
        for c in ("LOD_GroupToggle","LOD_GroupToggleMultiPoint","LOD_SimpleToggle","WallChunkLods"):
            n=near(c,x,z,w/2+2)
            if n:
                o[c]=len(n)
                if c.startswith("LOD_Group"):
                    q=R.do(*["get %s %s._levels[%d].VisibleDistance"%(n[0][0],c,i) for i in range(4)],quiet=True); o[c+" far"]=[re.search(r"= ([\d.]+)",b.lines[0]).group(1) for b in q if b.lines and not b.error and re.search(r"= ([\d.]+)",b.lines[0])]
                elif c=="LOD_SimpleToggle": q=R.do("get %s %s.VisibleDistance"%(n[0][0],c),quiet=True); o[c+" far"]=[b.lines[0][-30:] for b in q if b.lines]
        print("SCRIPTS",a,KD[a],(round(x),round(z),round(w)),o,flush=True)
    R.do("wait 2"); R.begin()
    for a,(x,z,w) in pl.items():
        for d in (30,100,150):
            R.do(probe("Stand",x,z-d,0),"wait 2"); R.look("%s_%d"%(a,d),x,z,w/2+2)
    R.finish(); R.replay()
    for (label,x,z,rad,c,shot) in R.at:
        a,b=[[t for t in ab.things((R.f/("%s.%s.txt"%(label,w))).read_text(encoding="utf-8")) if not t.root.startswith(SKIP)] for w in("run","rep")]
        k=lambda l:collections.Counter((t.sort,t.mesh) for t in l); m,n=k(a),k(b); print("ROOTS",label,collections.Counter(t.root[:34] for t in a).most_common(5)); print("DIFF",label,"run",len(a),"rep",len(b),"| run only",str(dict(m-n))[:500],"| rep only",str(dict(n-m))[:300],flush=True)
    R.sheet(); T.stop(); logs(); print(S.f)
