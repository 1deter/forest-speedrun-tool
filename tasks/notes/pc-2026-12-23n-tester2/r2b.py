"""T-1770: spot with the start state, one run; then the cases 1, 2, 3, 5"""
from bon import *; import shutil
M=G.mod(ab.RECORDER); ID="e2e-bonus"; ST=e2e.CONFIG/"savestates"; tg="call %s %s.ToggleReplayCamera"%(P,M)
LOGF=Path(r"C:\ForestCopies\2\BepInEx\LogOutput.log")
def R_(*l,**k):
    r=G.run(*l,errors_ok=True,**k)
    for b in r:
        if b.error: print("   !",b.cmd[-80:],b.error[:150])
    return r
def put_(id,i,v): return "call %s %s.set_ActiveBonus %s"%(LP,V%(IDX[id],i),v)
def note(m): 
    return [l.split("]",1)[-1].strip()[:330] for l in m() if re.search(r"upgrade|Exception|playFMOD|hands put back",l)]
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

def mat(n=2):
    r=R_(*["get %s %s"%(LP,(V%(IDX[83],i))+"."+q) for i in range(n) for q in("_bonusListener",)]); return [b.lines for b in r]

def fresh(): R_("restart "+ID,"wait 1.5",timeout=60)
def mats():
    r=R_("type ActiveBonusListenerMat 5 all")[0].lines; o=[]
    for l in r:
        m=re.search(r"#-?\d+",l)
        if m:
            q=G.run("get %s ActiveBonusListenerMat._renderers[0]._renderer.sharedMaterial.name"%m.group(0),"get %s GameObject.activeInHierarchy"%m.group(0),"get %s GameObject.name"%m.group(0),errors_ok=True); o.append([(b.lines or [b.error])[0].split(" = ")[-1][:60] for b in q])
    return o
if __name__=="__main__":
    w=sys.argv[1:]
    if "1" in w: fresh(); show("start state"); amount(29,2); R_(put_(29,0,"BurningAmmo"),put_(29,1,"-1")); case("1: 2 bombs, one burning, ESC",[tg])
    if "3" in w: fresh(); amount(29,2); R_(put_(29,0,"-1"),put_(29,1,"-1")); case("3: no upgrades, ESC",[tg])
    if "5" in w: fresh(); amount(29,2); R_(put_(29,0,"BurningAmmo"),put_(29,1,"-1")); case("5: Go in the replay",["go "+open("spot.txt").read().strip()])
    if "2" in w:
        fresh(); R_(*[put_(83,k,"PoisonnedAmmo") for k in range(3)],"call %s Inventory.Equip 79 false"%LP,"wait 1.5","hold AltFire 1.6","wait 1.2","shot b_own","wait 1"); print(mats())
        case("2: poison arrows, bow in hand, ESC",[tg]); R_("hold AltFire 1.6","wait 1.2","shot b_after","wait 1"); print(mats())
        os.system("COLS=2 python pic.py ../bow.jpg 800 b_own b_after") if os.name!="nt" else None
