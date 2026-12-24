"""h7.py: T-2254. rec = run zz-h with a shelter (5 m) and a flag; rep W H = its replay at a size"""
import json
from p507 import *
D_=r"C:/Users/user/AppData/Local/Temp/claude/s/994881144157/scratchpad/"; BP="call static:ForestOverlay.Game.BuildProbe "
FPJ=D_+"h7.json"; HX,HZ=636,-693; FX,FZ=664,-693
def ph(): R(["call static:System.Reflection.Assembly LoadFrom C:/Users/user/AppData/Local/Temp/claude/s/400844941323/scratchpad/ph1/out/Ph1.dll","set %s._probe._allTypes null"%BR,"call %s._probe._typeCache.Clear"%BR])
def clk(): return float(G(M+"._timer.Run.Recorder.Elapsed").split()[0])
def dump(n):
    out=[]
    for h in ("HomeWidget_Horizontal","FlagWidget"): R(["call static:Ph1 Dump %s%s_%s.txt %s"%(D_,n,h[:4],h)]); out.append(h[:4])
    return out
def lay(k,x,z,back,build=1): print(R([BP+"Stand %s %s 0"%(x,z-back),"wait .5",BP+"Make "+k,"wait .5",BP+"Aim %s %s 3"%(x,z),"wait .2",BP+"Place","wait .8"]+([BP+"Build %s %s 5"%(x,z),"wait 1"] if build else []))[-500:])
PL=(("house",HX,HZ+7,180),("flag",FX,FZ-3,0))
def rec():
    spot("zz-h"); R(["go zz-h","wait 1.5","tp 650 95.4 -686 0","wait .8"]); print("status",G(M+"._timer.Status")); at=[]
    for n,x,z,y in PL:
        R([BP+"Stand %s %s %d"%(x,z,y),"wait 1.5"]); T=clk(); S("r_"+n); dump("r_"+n); at.append([n,T,clk()])
    json.dump(at,open(FPJ,"w")); print(at); R(["call %s._timer.ManualAdvance"%M,"wait 1.5"]); print("status",G(M+"._timer.Status"))
def cards(n):
    for h in("Home","Flag"):
        for l in open(D_+"%s_%s.txt"%(n,h)):
            if l[:2]=="H " or l[:4]=="COPY": print(n,h,l.strip()[-150:] if l[0]=="H" else l.strip()[:300])
def on(w,h):
    RES(w,h); print("size",G("static:UnityEngine.Screen width"),G("static:UnityEngine.Screen height"))
def rep(tag):
    for n,T,_ in json.load(open(FPJ)):
        R(["set %s._clock.T %.3f"%(M,T+.6),"set %s._clock.Paused true"%M,"wait .5"]); S("p%s_%s"%(tag,n)); dump("p%s_%s"%(tag,n)); print("T",G(M+"._clock.T"))
def own(tag):
    for n,x,z,y in PL: R([BP+"Stand %s %s %d"%(x,z,y),"wait 1.2"]); S("o%s_%s"%(tag,n)); dump("o%s_%s"%(tag,n))
