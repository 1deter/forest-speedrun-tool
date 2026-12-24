"""food1.py setup: a lit fire with one raw steak, captured ~3 s old as a spot's start state"""
import sys,shutil; MO=sys.argv[1]; sys.argv=["x"]
from br import *; from r2b import *
Z="call static:Hq4 "; ID="zz506food"; J=Path("food.json"); W="static:TheForest.Utils.Scene WeatherSystem."; OUTD=Path(r"C:/Users/user/AppData/Local/Temp/claude/s/193901005551/scratchpad/t2/out")
def dll(): R_("call static:System.Reflection.Assembly LoadFrom C:/Users/user/AppData/Local/Temp/claude/s/193901005551/scratchpad/t2/dll/Hq4.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null")
def bag(): return said(R_("call static:TheForest.Utils.LocalPlayer Inventory.AmountOf 123 false")[0])
def st(n,show=True):
    p=OUTD/("fd_%s.txt"%n); v=said(R_(Z+"State "+p.as_posix())[0]); l=[q for q in p.read_text().splitlines() if q.startswith(("fire","food","stats"))]
    if show: print("  %-10s"%n," ; ".join(l),"| bag",re.findall(r"\d+",bag())[-1:]); 
    return l
if __name__=="__main__" and MO=="setup":
    f=folder("food"); A.only=["Fire"]; class_=type("S",(),{}); S=class_(); S.M=M; S.f=f; S.T=T=ab.Test(t,f,A)
    R_(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")],"tab close","call %sAllOff"%W,"tp 650 95.3 -693 0","wait 1.5"); dll(); R_(probe("Stand",650,-693,0),"wait 1"); T.spread(); layout(T,{"own":"Fire"}); R=Rec(S,None); x,z,w=put(R,"own","Fire")
    fi=near("Fire2",x,z,4)[0][0]; R_("call %s Fire2.Action_LightFire"%fi,"call %s Fire2.set_Fuel 400"%fi,"call static:TheForest.Utils.LocalPlayer Inventory.AddItem 123 2 true false null",probe("Stand",x,z-3,0),"wait 1"); st("nofood")
    print(said(R_(Z+"Steak %.1f %.1f 4 1"%(x,z),"wait 2.4")[0])); st("before"); a,b,c=G.pos()
    R_("capture zz506foodsrc","waitidle 30",timeout=60); (e2e.CONFIG/"savestates/segments").mkdir(exist_ok=True); shutil.copyfile(e2e.CONFIG/"savestates/zz506foodsrc.fosave",e2e.CONFIG/("savestates/segments/%s.fosave"%ID))
    (e2e.CONFIG/"segments/zz506f.txt").write_text("[segment]\nid       = %s\nname     = zzfood\ncategory = e2e\nspawn    = %.2f %.2f %.2f 0.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\nend      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish\n"%(ID,a,b,c,a,b+40,c,a,b+90,c)); R_("call %s %s.Reload"%(P,G.mod("practice")),"select "+ID)
    st("after"); J.write_text(json.dumps([x,z,a,b,c])); R_("shot fd0"); shots(OUTD,["fd0"]); print(x,z,G.pos())
