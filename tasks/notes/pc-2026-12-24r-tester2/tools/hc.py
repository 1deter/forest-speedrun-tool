"""hc.py: a shelter; the HomeWidget card read at 5, 9, 30 m in a run (I-1197)"""
import sys; sys.argv=["x"]
from k4 import *
from br import put,Rec,layout
H="HomeWidget_Horizontal"
def dllP(): R_("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t69/dll/Ph1.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
def dump(n): return "call static:Ph1 Dump %s/%s.txt %s"%(BD,n,H)
if __name__=="__main__":
    t0=time.time(); dllP(); print(R_(dump("c_pre"))[0].lines); L=Tail(); f=folder("house"); A.only=["Shelter"]; S.f=f; S.T=T=ab.Test(t,f,A)
    R_(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")],"tab close","call %s %s._timer.SelectComparison Best"%(P,M))
    R_(probe("Stand",650,-693,0),"wait .8"); T.spread(); layout(T,{"h1":"Shelter"}); T.spot(); R=Rec(S,None); hx,hz=T.plots["h1"]; at=[]; R.begin(); put(R,"h1","Shelter"); R_("set static:PlayerPreferences ShowOverlayIcons false")
    for d in (5,9,30):
        n="c_%d"%d; r=R.do(probe("Stand",hx,hz+d,180),"wait 1.3",T.clock(),"shot "+n,dump(n)); at.append([d,[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if "Elapsed" in b.cmd][-1]])
    R_("set static:PlayerPreferences ShowOverlayIcons true"); m=t.log.mark(); R_("tp %.2f %.2f %.2f 0"%T.end,"wait 0.5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1)); shots(Path(BD),["c_%d"%d for d,_ in at]); Path(BD+"/hc.json").write_text(json.dumps([ab.SPOT,hx,hz,at])); print(ab.SPOT,hx,hz,at,round(time.time()-t0)); logs_(L)
