import sys; ARGV=list(sys.argv)
"""w1.py esc:<spot>:<h> | end | qload:<h> | cp:<h> ... : replay leave checks with a spear and rebreather"""
exec(open("wr.py").read().split("for i,h in enum")[0].split("ns=[]; p=pos()")[0]); from ax import *
from bb import bc
ns=[]; k0=[0]
def sh(n): n="%s%02d%s"%(TAGP,k0[0],n); k0[0]+=1; S(n,w=960,wait=.05); ns.append(n)
def open_(spot):
    for row in (0,207,247):
        if row: ck(700,row); time.sleep(.3)
        if has_watch(): return
    S("nowatch",w=960); raise SystemExit("no WATCH")
def w(spot,h,wait=True):
    p=pos(); key(F2); time.sleep(.5); R(["select "+spot,"tab practice","wait .4"]); open_(spot); front(); I.point_at(1600,1020); time.sleep(.08); I.mouse(0,0,0,2); time.sleep(.05); I.mouse(0,0,0,4); t0=time.time()
    while wait and not log(p,"Replay camera: on") and time.time()-t0<40: time.sleep(.1)
    time.sleep(h); return p
def fin(l,p):
    live(l); info(l); bc(l); print("   open",OPEN(),"view",G("%s Inventory.CurrentView"%LP),"scale",G("static:UnityEngine.Time timeScale")); sh("e"); print("   "+"\n   ".join(x[:230] for x in log(p,"Replay (camera|actors): (on|off|put|the replay ended|live|a state|worn|hands)|cancel|xception|cave switch|nemyKeeper")))
def go(a):
    f=a.split(":"); print("=====",a,flush=True)
    if f[0]=="prep": R(["set static:Cheats GodMode true","restart zzt119w","wait 6","tab close"]); return
    if f[0]=="esc":
        R(["restart zzt119w","wait 5"]); put(); info("before"); sh("b"); p=w(f[1],float(f[2]),False); key(ESC); time.sleep(3)
        for _ in range(40):
            if log(p,"cancel|Replay camera: off") : break
            time.sleep(.5)
        time.sleep(3); 
        if OPEN()=="True": sh("m"); key(F2); time.sleep(.5)
        fin("after ESC",p)
    if f[0]=="end":
        R(["restart zzt119w","wait 5"]); put(); info("before"); sh("b"); p=w("zzt119w",3); sh("w"); info("watching"); t0=time.time()
        while not log(p,"Replay camera: off") and time.time()-t0<14: time.sleep(.3); 
        print("closed after %.1f"%(time.time()-t0)); time.sleep(.5); sh("x")
        if not log(p,"Replay camera: off"): key(ESC)
        time.sleep(2); fin("after the end",p)
    if f[0] in("qload","cp"):
        B0="zzcp" if f[0]=="cp" else "zzt119w"; R(["restart "+B0,"wait 5"])
        if f[0]=="qload" and "zz-r" not in made: R(["tp 135 88 -738","wait 1.5","call %s Inventory.StashEquippedWeapon false"%LP,"call %s Inventory.StashLeftHand"%LP,"wait .5","call %s Inventory.Equip 48 false"%LP,"wait 1.5"]); info("the state"); R(["capture zz-r","wait 1"]); made.append("zz-r"); 
        put(); R(["tp 120 88 -735","wait 1.5"]); info("before")
        p=w("zzcp" if f[0]=="cp" else "zzt119w",float(f[1])); sh("w"); R(["restore zz-r" if f[0]=="qload" else "call BepInEx_Manager OverlayPlugin._host._modules[practicerun].RestartFromCheckpoint 0"]+(["waitidle","wait "+f[2]] if len(f)>2 else []))
        if len(f)>2: 0; R(["restart "+B0]); print("restart after it")
        time.sleep(4); 
        if OPEN()=="True": sh("m"); key(F2); time.sleep(.5)
        fin("after "+a,p); q1=P(); key(ESC); time.sleep(1); print("ESC after: moved",q1,P(),"scale",G("static:UnityEngine.Time timeScale")); 
        if G("static:UnityEngine.Time timeScale")=="0": key(ESC); time.sleep(1)
made=[]
if __name__=="__main__":
    TAGP=ARGV[1]
    for a in ARGV[2:]: go(a)
    subprocess.run([sys.executable,"sh.py",TAGP+"_all","4","480"]+ns)
