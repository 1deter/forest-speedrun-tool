"""step 7 on water: a raft and a houseboat rowed in a run; s7w.py"""
from s7 import *
import pickle
CAM_RUN="get static:TheForest.Utils.LocalPlayer MainCam.transform.position"
ME="get player Transform.position"
def vec(b): return e2e.parse_vec(b.lines[0])
def num(b): return float(e2e.parse_value(b.lines[0]).split()[0])
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def ln(a): return sum(x*x for x in a)**.5
class Boat:
    def __init__(s,R,name,at,boat): s.R=R; s.name=name; s.at=at; s.boat=boat; s.smp=[]; s.shots=[]
    def sample(s,n,shot=None,pre=(),who="run"):
        """n times: clock, camera, everything drawn, camera, clock"""
        L=list(pre); ck=s.R.T.clock() if who=="run" else "get %s %s.T"%(P,s.R.c); cam=CAM_RUN if who=="run" else "get %s %s._replayCam.Camera.transform.position"%(P,s.R.S.M)
        fs=[]; x,z=s.c
        for k in range(n):
            f=s.R.f/("%s_%s_%04d.txt"%(s.name,who,len(s.smp)+k)) if who=="run" else s.R.f/("%s_%s_%s.txt"%(s.name,who,time.time_ns()+k)); fs.append(f)
            L+=[cam,ck,ck,probe("Drawn",x,z,26,f)]
        if shot: L+=[ck,"shot run_"+shot]
        r=[b for b in s.R.do(*L,timeout=90) if b.cmd in(ck,cam)]; out=[]
        for k in range(n):
            a=r[3*k:3*k+3]; c1,c2=num(a[1]),num(a[2]); d=c2-c1; out.append(dict(t=c2+d,tc=c1-d,dt=d,at=s.c,cam=vec(a[0]),f=f"{fs[k]}"))
        if shot: s.shots.append((shot,num(r[-1])))
        return out
def boat_parts(f,root):
    return [q for q in ab.things(Path(f).read_text(encoding="utf-8")) if q.sort=="mesh" and (root in q.root or q.root.startswith("ForestOverlay"))]
if __name__=="__main__":
    with Session("s7w",[]) as S:
        T=S.T; T.centre=T.gate=(690,-425); T.width={}; T.plots={}; T.spot(); R=Rec(S,None); R.begin(); boats=[]
        for name,kind,root,z0 in(("raft","Raft","RaftBuilt",-320),("house","HouseBoat","HouseBoat_Small",-262)):
            B=Boat(R,name,z0,kind); B.root=root; B.c=(692,z0+12); boats.append(B)
            R.do("tp 690 44 %d 0"%z0,"wait 1.2",probe("Make",kind),"wait .5",probe("Place"),"wait .3",probe("Build",690,z0,24),"wait 2")
            h=[q for q in near("RaftPush",690,z0+14,24)]; print(name,h)
            o,p=[q for q in h if abs(q[1][2]-(z0+10))<16][0]; B.o=o; B.runs=[]; seat=vec(R.do("get %s RaftPush._driverPos.position"%o)[0]); print("  seat",seat)
            R.do("tp %.2f %.2f %.2f 0"%(seat[0],seat[1]+1.6,seat[2]),"wait 1.5"); B.smp+=B.sample(2,name+"_stands")
            R.do("call %s RaftPush.GrabEnter"%o,"press Take 3","wait 1.5"); print("  state",R.do("get %s RaftPush._state"%o)[0].lines)
            for k,(ax) in enumerate((0,1,0)):
                B.runs.append(len(B.smp))
                B.smp+=B.sample(6,"%s_row%d"%(name,k),(["axis Horizontal %d 1.2"%ax] if ax else [])+["hold Fire1"]); B.smp+=B.sample(3,None,["release Fire1"])
                p=vec(R.do("get %s RaftPush._raft.transform.position"%o)[0]); print("   at",p); B.c=(p[0],p[2])
            R.do("press Take 3","wait 1.2"); print("  state",R.do("get %s RaftPush._state"%o)[0].lines)
            # on foot on it while it glides: a shove by the game's own force
            R.do("call %s RaftPush.PushRaft ForwardRight"%o,quiet=True); B.runs.append(len(B.smp)); B.smp+=B.sample(6,name+"_foot",["axis Vertical .6 .7"]); B.smp+=B.sample(2)
            print("  samples",len(B.smp),"longest",max(q["dt"] for q in B.smp))
        shots(R.f,["run_"+a for B in boats for a,_ in B.shots])
        R.at=[]; R.finish()
        for B in boats: B.R=None
        pickle.dump([(B.name,B.root,B.c,B.smp,B.shots) for B in boats],open(R.f/"boats.pkl","wb"))
        print(S.f); (SP/"last.txt").write_text(str(S.f))
        import s7wr; s7wr.replay(R,boats); T.stop()
