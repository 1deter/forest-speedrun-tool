"""p507.py setup|rec: run P (T-2101): hits by a cannibal, a skinny one and a mutant, first death by a fall, ends in Cave 2"""
import sys
from rbar import *
SEG=os.path.join(os.path.dirname(q.DIR),"segments"); PR="BepInEx_Manager OverlayPlugin._host._modules[practice]"; LG=q.LOG
ID=os.environ.get("PID_","zz-p")
def lines(m,pat):
    f=open(LG,"rb"); f.seek(m); return [l.split("] ",1)[-1][:260] for l in f.read().decode("utf-8","replace").splitlines() if re.search(pat,l) and "Bridge #" not in l]
def spot(i,check=""):
    open(os.path.join(SEG,i+".txt"),"w").write("[segment]\nid       = %s\nname     = %s\ncategory = Segments\nspawn    = 650 95.05 -693 0 0\nstart    = zone 650 95.05 -686 3\n%send      = zone 650 400 -693 3\n"%(i,i.replace("-"," "),check)); R(["call %s.Reload"%PR])
F="call static:Fp7 "; BR="BepInEx_Manager OverlayPlugin._host._modules[bridge]"
KINDS=(("a","amount_male"),("b","amount_male_skinny"),("c","amount_armsy"))
def ret(c): return re.findall(r"returned (.*)",R([c]))
def dll(): R(["call static:System.Reflection.Assembly LoadFrom C:/Users/%USERNAME%/AppData/Local/Temp/claude/s/400844941323/scratchpad/fp4/out/Fp7.dll","set %s._probe._allTypes null"%BR,"call %s._probe._typeCache.Clear"%BR])
def god(v): R(["set BepInEx_Manager OverlayPlugin._host._modules[%s]._godModeCfg.Value %s"%(DM,str(v).lower()),"wait .3"]); return G("static:Cheats GodMode")
DM="deathtools"
def start():
    R(["set static:Cheats InfiniteEnergy true","set static:Cheats NoEnemies false","tab close","go "+ID,"wait 1.5"]); m=os.path.getsize(LG); open("p507.mark","w").write(str(m))
    R(["tp 650 95.4 -686 0","wait .8"]); print("status",G(M+"._timer.Status"),P())
def mk(): return int(open("p507.mark").read())
def hk(kinds,sec):
    m=mk(); t=tb=time.time(); need=set(kinds)
    while time.time()-t<sec and need:
        R(["set player PlayerStats.Health 100","wait .08"]*2)
        for l in lines(m,"hit-by-enemy"):
            for k in list(need):
                if "(%s)"%k in l: need.discard(k); print("%.1f"%(time.time()-t),l,flush=True)
        if time.time()-tb>1.5: tb=time.time(); R([F+"Bring %s 4.5"%k for k in need]+["set player PlayerStats.Health 100"])
    print("missing",need,ret(F+"Near") if need else "")
def hits():
    R([F+"Enemy a amount_male=1 650 -676",F+"Enemy b amount_male_skinny=1 652 -676","wait 1"]); hk(["regularMale","skinnyMale"],25); S("p_hit"); R([F+"Clear","set player PlayerStats.Health 100"])
def armsy(): R([F+"Enemy c amount_armsy=1 650 -676","wait 1"]); hk(["creepyArmsy"],25); S("p_arm"); R([F+"Clear","set player PlayerStats.Health 100"])
def clear(): print(ret(F+"Clear")); R(["set static:Cheats NoEnemies true","wait 1"])
def fall():
    R(["set player PlayerStats.Health 100","tp 650 190 -686 0"]); t=time.time(); w=[0,0,0]
    while time.time()-t<45:
        time.sleep(.4); w=[float(v) for v in re.findall(r"-?\d+\.?\d*",P())]
        if w[0]<-600: break
    print("woke %.1f s"%(time.time()-t),P(),G("player PlayerStats.Health"))
def fin():
    m=mk(); S("p_wake"); print(P()); R(["call %s._timer.ManualAdvance"%M,"wait 2"]); print("status",G(M+"._timer.Status")); print("\n".join(lines(m,"Game event|finished|Replay (marks|keys)|cave|Cave|xception|not kept|death|captured")))
if __name__=="__main__":
    for a in sys.argv[1:]: globals()[a]() if a!="setup" else spot(ID)
