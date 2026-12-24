"""h4.py on|off: a shelter, the yellow-door house at 5, 9, 20 m (+40): dumps and pictures; the run is kept"""
import sys; AV_=sys.argv[:]; sys.argv=["x"]
from k4 import *
from br import put,Rec,layout
def dllC(): dll9(); R_("call static:Zq1 x") if 0 else None; R_("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t64/probeC/out/FpC.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null")
def house(n,x,z): return "call static:FpC House %s/%s.txt %.2f %.2f 6"%(BD,n,x,z)
if __name__=="__main__":
    dllC(); TG_=AV_[1]; L=Tail(); f=folder("house"); A.only=["Shelter"]; S.f=f; S.T=T=ab.Test(t,f,A)
    R_(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")],"tab close","call %s %s._timer.SelectComparison Best"%(P,M))
    R_(probe("Stand",650,-693,0),"wait .8"); T.spread(); layout(T,{"h1":"Shelter"}); T.spot(); R=Rec(S,None); hx,hz=T.plots["h1"]; at=[]; R.begin(); put(R,"h1","Shelter"); R_("set static:PlayerPreferences ShowOverlayIcons %s"%("true" if TG_=="on" else "false"))
    for d in (5,9,20,40):
        n="h%s_%d"%(TG_,d); r=R.do(probe("Stand",hx,hz+d,180),"wait 1.3",T.clock(),"shot "+n,house(n,hx,hz)); at.append([d,[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if "Elapsed" in b.cmd][-1]])
    R_("set static:PlayerPreferences ShowOverlayIcons true"); m=t.log.mark(); R_("tp %.2f %.2f %.2f 0"%T.end,"wait 0.5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1)); shots(Path(BD),["h%s_%d"%(TG_,d) for d,_ in at]); Path(BD+"/house_%s.json"%TG_+"").write_text(json.dumps([ab.SPOT,hx,hz,at])); print(ab.SPOT,hx,hz,at); logs_(L)
