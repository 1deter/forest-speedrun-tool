"""T-1588 39 / gate 5: seam5.py <kind> <border m>: a building while the runner crosses the border between two of its looks; its meshes at every sample, run against replay at 1x"""
import sys; KIND,BD=sys.argv[1],float(sys.argv[2]); sys.argv[1:]=["b"]
from b23 import *
def cnt(f,x,z,rad): return collections.Counter(re.sub(r"\(.*","",t.mesh) for t in ab.things(f.read_text(encoding="utf-8")) if t.sort=="mesh" and not t.root.startswith(SKIP) and (t.root=="ForestOverlay_Building" or "Built" in t.root or "Holder" in t.root))
def short(c): return "none" if not c else "+".join("%s:%d"%(k[:16],v) for k,v in sorted(c.items(),key=lambda q:-q[1])[:4])+(" (%d)"%sum(c.values()))
with Session("seam5",[KIND]) as S:
    T=S.T; T.spread(); layout(T,{"b":KIND}); T.spot(); R=Rec(S,None); x,z,w=put(R,"b",KIND); rad=w/2+2.5; R.begin(); ev=[]
    def samp(tag,pre,n,gap,release=()):
        L=list(pre)
        for k in range(n): L+=["wait %s"%gap,T.clock(),"get player Transform.position",probe("Drawn",x,z,rad,R.f/("%s%02d.run.txt"%(tag,k)))]
        r=R.do(*L,*release); c=[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if b.cmd.startswith("get ") and "Elapsed" in b.cmd]; p=[e2e.parse_vec(b.lines[0]) for b in r if b.cmd=="get player Transform.position"]
        s=[(a,((q[0]-x)**2+(q[2]-z)**2)**.5,cnt(R.f/("%s%02d.run.txt"%(tag,k)),x,z,rad)) for k,(a,q) in enumerate(zip(c,p))]; ev.append((tag,s))
    st=lambda d,y=0: probe("Stand",x,z-d,y)
    if os.environ.get("REP"):
        for d in (46,110):
            R.do(st(5),"wait 1"); hb=near("BuildingHealth",x,z,w/2+7) or near("BuildingHealth",x,z,60); print("health",[(round(q[1][0]-x,1),round(q[1][2]-z,1)) for q in hb]); b=sorted(hb,key=lambda q:e2e.dist(q[1],(x,q[1][1],z)))[0][0]
            for i in (1,2): R.do(probe("Use",x,z,w/2+4,R.f/"u.log"),"wait .5")
            print("hit",(R.f/"u.log").read_text()[:90].replace("\n"," / "),[y.lines[-1][-22:] for y in R.do("get %s BuildingHealth.Hp"%b,quiet=True) if y.lines])
            samp("fix%d"%d,["call %s BuildingHealth.RespawnBuilding"%b,"wait .5",st(d+5)],30,.03); samp("fixback%d"%d,[st(5)],22,.03)
        pass
    R.do(st(20),"wait 1.5"); samp("out40",[st(BD-15),"wait 1.2",st(BD+25)],22,.03); samp("in40",[st(BD-15)],22,.03)
    samp("out100",[st(20),"wait 1.2",st(100+BD/3)],22,.03); samp("in100",[st(20)],22,.03)
    samp("runout",[st(BD-8,180),"wait 1.2","hold LeftShift" if 0 else "axis Vertical 1 3.2"],45,.03); R.do("wait 1.5")
    samp("runin",[st(BD+9),"wait 1.2","axis Vertical 1 3.2"],45,.03); R.do("wait 1")
    samp("edge",[st(BD+6),"wait .1"],25,.05)
    R.finish()
    def show(name,s):
        o=[];last=None
        for t_,d,c in s:
            v=short(c)
            if v!=last: o.append("%.2f s %.0f m %s"%(t_-s[0][0],d,v)); last=v
        print("  %-7s"%name," | ".join(o)[:700],flush=True)
    bad=0
    for tag,s in ev:
        t0=s[0][0]; import bisect; T_=[q[0] for q in s]
        n=len(s)+20; p=play(R,t0-.25,x,z,rad,n,.0,"p"+tag,False); D_=lambda t_: s[min(len(s)-1,max(0,bisect.bisect(T_,t_)-1))][1]
        r=[(t_,D_(t_),cnt(R.f/("p%s%02d.play.txt"%(tag,k)),x,z,rad)) for k,(t_,_) in enumerate(p) if t_<=T_[-1]+.05]
        print("==",tag); show("run",[(t0-.25,s[0][1],s[0][2])]*0+s); show("replay",[(a,b,c) for a,b,c in r]); e=[round(a-t0,2) for a,b,c in r if not c]; er=[round(a-t0,2) for a,b,c in s if not c]
        tot=max(sum(c.values()) for _,_,c in s); lo=min(sum(c.values()) for _,_,c in r); print("   samples run %d replay %d | none in run %s, none in replay %s | fewest run %d replay %d"%(len(s),len(r),er[:8],e[:8],min(sum(c.values()) for _,_,c in s),lo),flush=True)
    T.stop(); logs(); print(S.f)
