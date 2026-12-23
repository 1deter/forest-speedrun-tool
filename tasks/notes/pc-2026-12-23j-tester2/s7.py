from s7a import *
def handles(kind,x,z,rad=20):
    """[(#handle, name, (x,y,z))] of a component near a place"""
    r=G.run("type %s %d"%(kind,300),errors_ok=True)[0]; return [l for l in r.lines]
def near(kind,x,z,rad):
    out=[]
    for l in handles(kind,x,z):
        m=re.search(r"(#-?\d+)",l)
        if not m: continue
        r=G.run("get %s Transform.position"%m.group(1),errors_ok=True)[0]
        if r.error or not r.lines: continue
        p=e2e.parse_vec(r.lines[0])
        if abs(p[0]-x)<=rad and abs(p[2]-z)<=rad: out.append((m.group(1),p))
    return out
KINDS=["WallDefensiveGate","WallDoorway","TrapDeadfall","TrapSwingingRock","LogSled","FireStand","WallEx","LogCabin"]
if __name__=="__main__":
    with Session("s7",["WallDefensiveGate","WallDoorway","TrapDeadfall","TrapSwingingRock","LogSled","FireStand","Wall","LogCabin"]) as S:
        T=S.T; T.spread()
        for k in list(T.plots):
            if k not in ("WallDefensiveGate","WallDoorway","TrapDeadfall","TrapSwingingRock","LogSled","FireStand","Wall","LogCabin"): del T.plots[k]
        T.spot(); R=Rec(S,None); R.begin(); H={}
        # gate: opens by itself once; then shut and open
        x,z,w=make(R,"WallDefensiveGate"); R.do(probe("Stand",x,z-7,0),"wait 0.5"); R.look("gate0",x,z,9)
        g=near("WallDefensiveGate",x,z,10); print("gate",g)
        for i in (1,2):
            if g: R.do("call %s WallDefensiveGate.ToggleDoorStatusAction false"%g[0][0]); 
            for k,a in enumerate((.25,.2,1.2)): R.look("gate%d%s"%(i,"abc"[k]),x,z,9,after=a)
        # door pushed by its own body
        x,z,w=make(R,"WallDoorway"); R.do(probe("Stand",x,z-6,0),"wait 0.5"); d=near("WallDoor",x,z,8); print("door",d); R.look("door0",x,z,8)
        R.do(probe("Stand",x,z-3,0),"axis Vertical 1 1.6")
        for k in range(3): R.look("door%d"%(k+1),x,z,8,after=.45)
        for n,tag in (("TrapDeadfall","dead"),("TrapSwingingRock","rock")):
            x,z,w=make(R,n); R.do(probe("Stand",x,z-w/2-4,0),"wait 0.5"); R.look(tag+"0",x,z,w/2+3)
            R.do(probe("Use",x,z,w/2+3,R.f/(tag+".log")))
            for k,a in enumerate((.1,.25,.4,1.5)): R.look(tag+str(k+1),x,z,w/2+3,after=a)
        x,z,w=make(R,"FireStand"); R.do(probe("Stand",x,z-3,0),"wait .5"); R.look("fire0",x,z,4); R.do(probe("Use",x,z,5,R.f/"fire.log"))
        for k,a in enumerate((.6,2)): R.look("fire%d"%(k+1),x,z,4,after=a)
        x,z,w=make(R,"Wall"); R.do(probe("Stand",x,z-7,0),"wait .5"); R.look("wall0",x,z,9)
        for i in (1,2):
            R.do(probe("Use",x,z,9,R.f/("wall%d.log"%i))); R.look("wallhit%d"%i,x,z,9,after=.6)
        b=near("BuildingHealth",x,z,8); print("wall health",b,(R.f/"wall1.log").read_text())
        if b: print("  ",said(R.do("call %s BuildingHealth.Collapse %.2f,%.2f,%.2f"%((b[0][0],)+tuple(b[0][1])))[0])[:200])
        for k,a in enumerate((.3,.5,1,2,4)): R.look("fall%d"%(k+1),x,z,14,after=a)
        x,z,w=make(R,"LogCabin"); R.do(probe("Stand",x,z-w/2-3,0),"wait .5"); R.look("cabin0",x,z,w/2+3)
        for i in (1,2,3): R.do(probe("Use",x,z,w/2+3,R.f/("cab%d.log"%i))); R.look("cabin%d"%i,x,z,w/2+3,after=.7)
        x,z,w=make(R,"LogSled"); R.do(probe("Stand",x,z-9,0),"wait .5"); R.look("sled0",x,z,10)
        s_=near("activateSledPush",x,z,8); print("sled",s_)
        if s_:
            q=said(R.do("get %s Transform.root.name"%s_[0][0])[0]); print("  root",R.do("get %s Transform.root.name"%s_[0][0])[0].lines)
            for k in range(4): R.do("call %s Transform.root.Translate 0,0,0.8"%s_[0][0]); R.look("sled%d"%(k+1),x,z,12,after=.15)
        R.finish(); R.replay(); R.replay("back",-1); R.sheet(); T.stop()
        print("LOG"); 
        for l in open(e2e.LOG_FILE if hasattr(e2e,"LOG_FILE") else r"C:\ForestCopies\2\BepInEx\LogOutput.log",encoding="utf-8",errors="replace"):
            if "Replay buildings" in l or "Exception" in l: print("  ",l.strip()[:260])
        print(S.f)
