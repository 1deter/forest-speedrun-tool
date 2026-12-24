"""T-1770: spot with the start state, one run; then the cases 1, 2, 3, 5"""
from bon import *; import shutil
M=G.mod(ab.RECORDER); ID="e2e-bonus"; ST=e2e.CONFIG/"savestates"; tg="call %s %s.ToggleReplayCamera"%(P,M)
LOGF=Path(r"C:\ForestCopies\2\BepInEx\LogOutput.log")
def R_(*l,**k):
    r=G.run(*l,errors_ok=True,**k)
    for b in r:
        if b.error: print("   !",b.cmd[-80:],b.error[:150])
    return r
def put_(id,i,v): return "set %s %s.ActiveBonus %s"%(LP,V%(IDX[id],i),v)
def note(m): 
    return [l.split("]",1)[-1].strip()[:330] for l in m() if re.search(r"set back|upgrade|Exception|playFMOD|given back|put back",l)]
class Tail:
    def __init__(s): s.n=LOGF.stat().st_size
    def __call__(s): 
        with open(LOGF,"rb") as f: f.seek(s.n); return f.read().decode("utf-8","replace").splitlines()
def on(): 
    r=R_("tab close","select "+ID,tg,"wait 3"); a=G.get(P,M+"._camOn")
    if a!="True": print("  WATCH is not on:",a)
def amount(id,n):
    have=int(bonus(id,1)[-1]); 
    if have>n: R_("call %s Inventory.RemoveItem %d %d true false"%(LP,id,have-n))
    if have<n: R_("call %s Inventory.AddItem %d %d true false null"%(LP,id,n-have))
def setup():
    (ST/"segments").mkdir(exist_ok=True); shutil.copyfile(ST/"e2e-bonus-src.fosave",ST/"segments"/(ID+".fosave")); x,y,z=G.pos()
    e2e.segments(t,"[segment]\nid       = %s\nname     = e2e bonus\ncategory = e2e\nspawn    = %.2f %.2f %.2f 0.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\nend      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish"%(ID,x,y,z,x,y+40,z,x,y+70,z))
    m=t.log.mark(); R_("tab close","select "+ID,"restart "+ID,timeout=90); time.sleep(1); R_("wait 1","tp %.2f %.2f %.2f 0"%(x,y+40,z),"wait 4","tp %.2f %.2f %.2f 0"%(x,y+70,z),"wait 1"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1)); R_("tp %.2f %.2f %.2f 0"%(x,y,z),"wait 1")
def show(w): print("  %-14s bombs %s arrows %s"%(w,bonus(29,4),bonus(83,4)))
def case(name,out):
    print(name); m=Tail(); show("own"); on(); show("in the replay"); R_(*out,"wait 2"); print("  camera",G.get(P,M+"._camOn")); show("after"); print("  log",note(m))
if __name__=="__main__":
    print("RemoveItem",[l for l in R_("members PlayerInventory RemoveItem")[0].lines if "RemoveItem(" in l]); setup(); show("start state")
    amount(29,2); R_(put_(29,0,"BurningAmmo"),put_(29,1,"-1")); case("1: 2 bombs, one burning, ESC",[tg])
    R_(put_(29,0,"-1"),put_(29,1,"-1")); case("3: no upgrades, ESC",[tg])
    R_(put_(29,0,"BurningAmmo"),put_(29,1,"-1")); case("5: Go in the replay",["go "+open("spot.txt").read().strip()])
