"""s3.py quick|spot|save|full : T-2154 3 and T-2151 6"""
import sys; MO=sys.argv[1]; sys.argv[1]="none"
from hold import *
def count():
    o={}
    for k in("Cook","enableEffigy"):
        l=[q for q in R_("type %s 300"%k)[0].lines if re.search(r"#-?\d+",q)]; o[k]=len(l)
        if "v" in sys.argv: print("\n".join("     "+q[:120] for q in l))
    return o
if G.get(P,M+"._timer.ReferenceAttempt") in (None,"null"): R_("tab close","select "+ID,"restart "+ID,"wait 1.5",timeout=60)
R_("tab close","select "+ID,"call %s %s._timer.SelectComparison Best"%(P,M))
def cyc(name,secs=5,after=()):
    L=Tail(); c=count(); a=st(name+"_a"); watch()
    if not on_(): sys.exit("no watch")
    d=float(G.get(P,C+".Duration").split()[0]); R_(*to(40),"wait %s"%secs,"shot %s_in"%name); b=st(name+"_b"); esc(); time.sleep(1.2); e=st(name+"_e")
    print(name,"on",on_(),"found just before",c,"after",count()); print("  in it:"); diff(a,b); print("  after:"); diff(a,e); logs_(L); return e
def potsteak():
    put(R,"own2","Fire"); x2,z2=pl["own2"]; R_(probe("Stand",x2,z2-4.5,0),"wait .7","call %s Fire2.Action_LightFire"%near("Fire2",x2,z2,4)[0][0],"wait 1"); print(said(R_(Z+"Steak %.1f %.1f 0 1"%(x2,z2))[0]))
    R_(probe("Stand",ox-3,oz-6,30),"wait .7"); h=near("Fire2",ox,oz,4)[0][0]; p=re.search(r"#-?\d+",said(R_("get %s Fire2.waterCleaningItem._cookPrefab"%h)[0])).group(0)
    R_("call %s Fire2.set_Fuel 100"%h,"call %s Fire2.SpawnFoodPrefab %s true 1"%(h,p),"wait 1.5"); print(said(R_(Z+"Stew %.1f %.1f 0"%(ox,oz))[0])); R_("wait 2")
if MO=="quick":
    if "new" in sys.argv: potsteak(); print(said(R_("capture e2e-own60","waitidle 30",timeout=60)[0])[:80])
    R_("restore e2e-own60","waitidle 40","wait 1",timeout=60); cyc("qk")
    R_("restore e2e-own60","waitidle 40","wait .6",timeout=60); cyc("qk06")
if MO=="spot":
    sys.argv.append("spot"); cyc("sp")
if MO=="save":
    R_("call %s Fire2.set_Fuel 100"%near("Fire2",ox,oz,4)[0][0]); print(said(R_(Z+"Steak %.1f %.1f 4 1"%(ox,oz),"wait 1")[0]))
    a=cyc("sv") if "ctl" not in sys.argv else None; L=Tail(); R_("call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 1"); h=re.search(r"#-?\d+"," ".join(R_("type SaveSlotSelectionScreen")[0].lines))
    a=st("sv_s"); R_("call %s SaveSlotSelectionScreen.OnSlotSelection Slot2"%h.group(0),"wait 4","shot sv_saved"); e2e.to_title(t); time.sleep(1); e2e.load_slot(t,2); dll(); R_(*CH,"tab close","wait .3","shot sv_loaded"); e=st("sv_l")
    print("  saved:"); pstate(a); print("  loaded:"); pstate(e); logs_(L); sheet(["sv_saved","sv_loaded"],"hold_sv.jpg",c=2)
if MO=="liz":
    x2,z2=pl["own2"]; R_("restore e2e-own60","waitidle 40","wait 1",timeout=60); print([ (k,v) for k,v in st("lz0").items() if k.startswith("food")]); print(said(R_(Z+"Steak %.1f %.1f 0 1"%(x2,z2),"wait 1","capture e2e-own61","waitidle 30","restart "+ID,"wait 1.5","restore e2e-own61","waitidle 40","wait 1.5",timeout=60)[0])); print([ (k,v) for k,v in st("lz1").items() if k.startswith("food")])
if MO=="full":
    pl["e3"]=[pl["own2"][0],pl["own2"][1]]; T_.plots=pl; T_.width["e3"]=2.87; T_.folder.mkdir(exist_ok=True,parents=True); put(R,"e3","EffigySmall")
    print(said(R_(Z+"Steak %.1f %.1f 3 1"%tuple(pl["x"]),"wait 1")[0])); print(len([q for q in R_("type Cook 9000 max=200 all")[0].lines if "#" in q]),"Cook in all"); cyc("fl"); print([k for k in st("fl_z") if k.startswith(("food","eff"))])
