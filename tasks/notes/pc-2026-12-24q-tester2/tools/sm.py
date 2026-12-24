from s3r import *
TM="get static:UnityEngine.Time time"
def tv(b): return float(re.search(r"-?[\d.]+",b.lines[-1].split("=")[-1]).group(0))
def door(tag,do=True):
    """to the Cave 5 door, press Take, WATCH .6 s on"""
    R("select zzs","go zzs","wait 1","tp 598.94 69.11 940.89 104","wait 5","tab close"); cmpbest(); snap(tag+"_pre")
    R("axis Vertical 1 2.5","wait 2.7","call %s %s._timer.Run.Abort"%(P,M)); print("at the door",pos()); b=bag(tag=tag+" bag"); m=mark()
    r=R("press Take","wait .6",TM,*(["call %s %s.ToggleReplayCamera"%(P,M)] if do else [])); tw=tv(r[2]); 
    json.dump([b[0],[[list(k),v] for k,v in b[1].items()],tw,m],open(O+"/%s.json"%tag,"w")); print("WATCH at",tw)
    for _ in range(40):
        if on(): break
        time.sleep(.2)
    if not on(): R("shot refused"); shot("refused"); sys.exit("no replay")
    print("cam",on(),"T",g(C+".T"),g(C+".Duration")); return b,tw,m
def bagx(b,tw,te,tag):
    n=bag(show=False); s=(tw-b[0])+(n[0]-te); w=0
    for k in b[1]:
        x,y=b[1][k],n[1].get(k,[]); print("  ",k,len(x),len(y),[(round(q[0]-(p[0]-s),2)) for p,q in zip(x,y)],"left now",[q[0] for q in y])
if __name__=="__main__":
    if "door" in A0:
        z(I_+"AddItem 123 2 true false null","wait .3",show=False); door("sa"); at_t([6.3,24.0],["sa_craft","sa_bush"],1.5)
        time.sleep(.5); print("end T",T(),own(state("sa_in"))); shot("sa_craft","sa_bush"); sheet(["sa_craft","sa_bush","r2"],"sa.jpg",900,2)
