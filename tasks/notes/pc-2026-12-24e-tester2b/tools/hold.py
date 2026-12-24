"""hold.py rec|own|food|case <len> <way>|st <name> : T-2151 / T-2150. One run in rain that breaks a fire lit before it, lights another, burns a bush; own things beside it"""
from br import *; from r2b import *
import shutil,subprocess,lib
Z="call static:Hq4 "; C=M+"._clock"; mode=sys.argv[1]; J=Path("hold.json"); W="static:TheForest.Utils.Scene WeatherSystem."
CH=["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")]
def dll(): R_("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t56/probe4/out/Hq4.dll","call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t53/probe/out/Zq1.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null")
def st(n,show=False):
    p=f/("st_%s.txt"%n); r=R_(Z+"State "+p.as_posix()); v=said(r[0])
    if not v.startswith("state"): print("   ! state",v[:200])
    l=p.read_text().splitlines()
    if not show: print("   "+n,"|".join([l_ for l_ in l if l_.startswith("falls")]))
    if show: print("\n".join("   "+q for q in l))
    return {q.split("|")[0]:q.split("|")[1:] for q in l}
def diff(a,b,tol=.11):
    """what is other: numbers further apart than tol, words that differ"""
    o=[]; same=0
    for k in sorted(set(a)|set(b)):
        if k in("time","falls","weather"): continue
        if k not in a or k not in b: o.append("%s only %s"%(k,"before" if k in a else "after")); continue
        d=[]
        for x,y in zip(a[k],b[k]):
            nx,ny=re.findall(r"-?\d+\.\d+",x),re.findall(r"-?\d+\.\d+",y)
            if x!=y and (len(nx)!=len(ny) or re.sub(r"-?\d+\.\d+","",x)!=re.sub(r"-?\d+\.\d+","",y) or any(abs(float(i)-float(j))>tol for i,j in zip(nx,ny))): d.append("%s -> %s"%(x,y))
        if d: o.append(k+": "+", ".join(d))
        else: same+=1
    print("   same %d (game time %+.1f s)"%(same,float(b["time"][0])-float(a["time"][0])),"| OTHER:" if o else "", "; ".join(o)[:900]); return o
def on_(): return G.get(P,M+"._camOn")=="True"
def watch(view="FirstPerson"):
    print("  ",said(R_("call static:Zq1 Watch" if "spot" in sys.argv else Z+"Watch0")[0]))
    for _ in range(80):
        if on_(): break
        time.sleep(.2)
    else: print("   ! WATCH is not on"); return
    R_("set %s %s._camView %s"%(P,M,view))
def to(T,pause="false"): return ["set %s %s._camSnap true"%(P,M),"set %s %s.T %.3f"%(P,C,T),"set %s %s.Paused %s"%(P,C,pause)]
def esc(): subprocess.run([sys.executable,str(lib.R)+"/scripts/sendinput.py","key","0","01","0.06"],capture_output=True,text=True)
def logs_(L): 
    for q in L():
        q=q.split("]",1)[-1].strip()
        if "Bridge #" not in q and re.search(r"Exception|run on under|putting .* back failed|stood still|currentScheme|not recorded|was not kept",q): print("   LOG",q[:300])
def sheet(n,out,w=640,c=3):
    from PIL import Image,ImageDraw
    shots(f,n); h=w*9//16; o=Image.new("RGB",(c*w,-(-len(n)//c)*h))
    for i,k in enumerate(n): im=Image.open(f/(k+".png")).convert("RGB").resize((w,h),Image.LANCZOS); ImageDraw.Draw(im).text((5,h-14),k,fill="yellow"); o.paste(im,((i%c)*w,(i//c)*h))
    o.save("C:/ForestCopies/t56/"+out,quality=82)
class S: pass
S.M=M
if mode=="rec":
    f=folder("hold"); A.only=["Fire","WaterCollector","TreeSapCollector","EffigySmall","DryingRackLite"]; S.f=f; S.T=T=ab.Test(t,f,A); ID="e2e-hold-"+f.name[-6:]
    e2e.load_slot(t,5) if not e2e.in_game(G) else None
    R_(*CH,"tab close","call %s %s._timer.SelectComparison Best"%(P,M),"call %sAllOff"%W); dll(); T.spread()
    layout(T,{"x":"Fire","y":"Fire","own":"Fire","own2":"Fire","rain":"WaterCollector","sap":"TreeSapCollector","e1":"EffigySmall","e2":"EffigySmall","rack":"DryingRackLite"}); print({k:v for k,v in T.plots.items()})
    R=Rec(S,None); x,z,w=put(R,"x","Fire"); R_("call %s Fire2.Action_LightFire"%near("Fire2",x,z,4)[0][0],"wait 1"); a,b,c=G.pos()
    src="e2e-holdsrc-"+f.name[-6:]; R_("capture "+src,"waitidle 30","wait 1",timeout=60); (ST/"segments").mkdir(exist_ok=True); shutil.copyfile(ST/(src+".fosave"),ST/"segments"/(ID+".fosave"))
    e2e.segments(t,"[segment]\nid       = %s\nname     = e2e hold\ncategory = e2e\nspawn    = %.2f %.2f %.2f 0.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\nend      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish"%(ID,a,b,c,a,b+40,c,a,b+90,c))
    m=t.log.mark(); at=[]
    def look(n,*pre):
        r=R.do(*pre,T.clock(),"shot run_"+n); at.append([n,[float(e2e.parse_value(q.lines[0]).split()[0]) for q in r if "Elapsed" in q.cmd][-1]])
    R_("tab close","select "+ID,"restart "+ID,timeout=90); R_("wait 2","tp %.2f %.2f %.2f 0"%(a,b+40,c),"wait .5"); t0=time.time(); print("run",G.get(P,M+"._timer.Status"))
    R_("call %sTurnOn Heavy"%W); look("lit",probe("Stand",x,z-4.5,0),"wait 1.5"); hb=sorted(near("BuildingHealth",x,z,4),key=lambda q:abs(q[1][0]-x)+abs(q[1][2]-z))[0]
    print(said(R_(Z+"Rain")[0])); look("gone","call %s BuildingHealth.Collapse %.2f,%.2f,%.2f"%((hb[0],)+tuple(hb[1])),"wait 2.5")
    y=put(R,"y","Fire"); R_(probe("Stand",y[0],y[1]-4.5,0),"wait .5","call %s Fire2.Action_LightFire"%near("Fire2",y[0],y[1],4)[0][0],"wait 1"); print(said(R_(Z+"Foods %.1f %.1f"%y[:2])[0])); print(said(R_(Z+"Steak %.1f %.1f 0 1"%y[:2])[0]),said(R_(Z+"Burn %.1f %.1f 25"%y[:2])[0]))
    look("y1","wait 2"); look("y2","wait 6")
    while time.time()-t0<70: R_("wait 5")
    look("late"); R_("tp %.2f %.2f %.2f 0"%(a,b+90,c),"wait .5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1)); R_("call %sAllOff"%W,"set %sRaining false"%W)
    J.write_text(json.dumps(dict(f=str(f),id=ID,src=src,plots=T.plots,width=T.width,start=T.centre,at=dict(at),y=list(y[:2]))))
    sheet(["run_"+q[0] for q in at],"hold_run.jpg"); sys.exit()
j=json.loads(J.read_text()); f=Path(j["f"]); ID=j["id"]; pl=j["plots"]; S.f=f
class T_: pass
S.T=T_; T_.folder=f; T_.plots=pl; T_.width=j["width"]; R=Rec(S,None); ox,oz=pl["own"]
def food(k=4): 
    for i in range(1): print("  ",said(R_("call %s Fire2.set_Fuel 100"%near("Fire2",ox,oz,4)[0][0],Z+"Steak %.1f %.1f %d 1"%(ox,oz,k))[1]))
if mode=="own":
    L=Tail(); R_(*CH,"tab close","select "+ID,"restore "+j["src"],"waitidle 40","wait 2",timeout=90); dll(); R_("call %sAllOff"%W,"set %sRaining false"%W)
    for a_,k in(("own","Fire"),("rain","WaterCollector"),("sap","TreeSapCollector"),("rack","DryingRackLite"),("e1","EffigySmall"),("e2","EffigySmall")): put(R,a_,k)
    R_(probe("Stand",ox,oz-4.5,0),"wait .7","call %s Fire2.Action_LightFire"%near("Fire2",ox,oz,4)[0][0],"wait 1"); print(said(R_(Z+"Rack %.1f %.1f 0"%tuple(pl["rack"]))[0]))
    R_("call static:TheForest.Utils.LocalPlayer Inventory.AddItem 123 2 true false null")
    print(said(R_(Z+"Light %.1f %.1f"%tuple(pl["e1"]),"wait 1")[0])); print(said(R_("capture e2e-own","waitidle 30",timeout=60)[0])[:100]); st("own",True); logs_(L)
if mode=="st": st(sys.argv[2],True)
if mode=="back": R_(*CH,"tab close","select "+ID,"restore e2e-own","waitidle 40","wait 1.5",timeout=90); dll(); R_("set %s RainCollector._source._amount 3"%near("RainCollector",*pl["rain"],5)[0][0],"set %s TreesapSource._amount 4"%near("TreesapSource",*pl["sap"],5)[0][0]); st("back",True)

def ready():
    """watcher 8 m from the collector, dry, fuel and a new steak"""
    R_(*CH,"tab close",probe("Stand",pl["rain"][0]-6,pl["rain"][1]-6,45),"wait 1"); print("  ",[said(b)[:60] for b in R_("call %s Fire2.set_Fuel 100"%near("Fire2",ox,oz,4)[0][0],Z+"Steak %.1f %.1f 4 1"%(ox,oz),"wait 3")][1])
if mode=="case":
    # case <name> <from s> <way: esc|restart|state|tog> [keep]
    name,t0,way=sys.argv[2],float(sys.argv[3]),sys.argv[4]; L=Tail(); n=[]
    if "keep" not in sys.argv: ready()
    d=float(G.get(P,C+".Duration").split()[0]) if G.get(P,C+".Duration") else 0
    a=st(name+"_a"); watch(); R_(*to(t0),"wait 1.5"); b=st(name+"_b"); R_("shot %s_b"%name); n+=[name+"_b"]
    dur=float(G.get(P,C+".Duration").split()[0]); left=dur-t0-3; print("   replay from %.0f of %.0f s, plays %.0f s"%(t0,dur,left)); time.sleep(max(0,left-12))
    c=st(name+"_c"); R_("shot %s_c"%name); n+=[name+"_c"]; time.sleep(8); print("   T",G.get(P,C+".T"))
    print("  before WATCH / in it"); diff(a,b); diff(a,c)
    if way=="esc": esc(); time.sleep(1.2)
    if way=="tog": R_(tg,"wait 1")
    if way=="restart": R_("restart "+ID,"wait 1.5",timeout=60)
    if way=="state": R_("restore e2e-own","waitidle 40","wait 1",timeout=60)
    e=st(name+"_e"); print("  before WATCH / after it, camera",G.get(P,M+"._camOn")); diff(a,e)
    if "watchon" in sys.argv:
        for k in range(int(sys.argv[sys.argv.index("watchon")+1])):
            time.sleep(6); q=st(name+"_w%d"%k); print("   +%5.1f"%(float(q["time"][0])-float(e["time"][0]))," | ".join(k2.split(" #")[0]+" "+",".join(v) for k2,v in q.items() if k2.startswith(("food %.0f"%ox,"fire","effigy","rain","stats")))[:420])
    R_("shot %s_d"%name); n+=[name+"_d"]; sheet(n,"hold_%s.jpg"%name); logs_(L)
if mode=="after":
    # nothing stands still for good: new steak cooks, fire burns, the collector fills in rain
    n=int(sys.argv[2]); L=Tail(); ready(); R_("call %sTurnOn Heavy"%W); e=st("af")
    for k in range(n):
        time.sleep(9.5); q=st("af%d"%k); print("   +%5.1f"%(float(q["time"][0])-float(e["time"][0]))," | ".join(k2.split(" #")[0]+" "+",".join(v[:3]) for k2,v in q.items() if k2.startswith(("food %.0f"%ox,"fire","rain","stats")))[:330])
    R_("call %sAllOff"%W,"set %sRaining false"%W); logs_(L)
def pstate(q): print("     "+" | ".join(k2.split(" #")[0]+" "+",".join(v[:3]) for k2,v in q.items() if k2.startswith(("food","fire","effigy","bag 0","sap","rain","stats","burning"))))
if mode=="save":
    L=Tail(); ready(); a=st("sv_a"); pstate(a); watch(); R_(*to(20),"wait 4"); b=st("sv_b"); pstate(b)
    R_("call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 1","shot sv_screen"); h=re.search(r"#-?\d+"," ".join(R_("type SaveSlotSelectionScreen")[0].lines)); print("screen",h and h.group(0))
    R_("call %s SaveSlotSelectionScreen.OnSlotSelection Slot2"%h.group(0),"wait 4","shot sv_saved"); print("replay still on",on_()); c=st("sv_c"); pstate(c)
    e2e.to_title(t); time.sleep(1); R_("shot sv_title"); e2e.load_slot(t,2); dll(); R_(*CH,"tab close","wait .3"); e=st("sv_e"); pstate(e); sheet(["sv_screen","sv_saved","sv_title"],"hold_sv.jpg"); logs_(L)
def pot(q): return [k2.split(" #")[-1].split(" ",1)[-1]+" "+",".join(v[:4]) for k2,v in q.items() if k2.startswith("food %.0f"%ox) and "Meat" not in k2]
if mode=="pot":
    L=Tail(); R_(*CH,"tab close",probe("Stand",ox-3,oz-6,30),"wait .7"); h=near("Fire2",ox,oz,4)[0][0]; p=re.search(r"#-?\d+",said(R_("get %s Fire2.waterCleaningItem._cookPrefab"%h)[0])).group(0)
    print(said(R_("call %s Fire2.set_Fuel 100"%h,"call %s Fire2.SpawnFoodPrefab %s true 1"%(h,p),"wait 1.5")[1])[:120],said(R_(Z+"Stew %.1f %.1f 0"%(ox,oz))[0])); time.sleep(3); a=st("pt_a"); print("own",pot(a))
    watch(); R_(*to(62),"wait 1"); time.sleep(8); c=st("pt_c"); print("in it",pot(c)); R_("shot pt_c"); esc(); time.sleep(1.2); print("on",on_())
    e=st("pt_e"); print("after",pot(e)); print(said(R_(Z+"Stew %.1f %.1f 1"%(ox,oz))[0])); q0=st("pt_e2"); print("second in",pot(q0))
    for k in range(7): time.sleep(4.8); q=st("pt_%d"%k); print("  +%.1f"%(float(q["time"][0])-float(q0["time"][0])),pot(q))
    logs_(L)
def ef(q): return ["%s age %s %s %s of %s"%(k2.split(" #")[0],v[0].split()[-1],v[1],v[2],v[3].split()[-1]) for k2,v in q.items() if k2.startswith("effigy")]+[k2.split(" #")[0]+" "+v[0] for k2,v in q.items() if k2.startswith("burning")]
if mode=="eff":
    L=Tail(); R_(*CH,"tab close",probe("Stand",pl["e2"][0]-4,pl["e2"][1]-5,30),"wait .7"); h=near("enableEffigy",*pl["e2"],5)[0][0]
    print(said(R_("set %s enableEffigy.duration 25"%h,Z+"Light %.1f %.1f"%tuple(pl["e2"]))[1]),said(R_(Z+"Burn %.1f %.1f 25"%(ox,oz),"wait .7","shot ef_a")[0])); print("own",ef(st("ef_a")))
    watch(); R_(*to(62),"wait 1"); print("in it",ef(st("ef_b"))); time.sleep(8); print("in it",ef(st("ef_c"))); R_("shot ef_c"); esc(); time.sleep(1.2); print("on",on_(),"after",ef(st("ef_e")))
    for k in range(6): time.sleep(4.5); print("  ",ef(st("ef_%d"%k)))
    R_("shot ef_d")
    # break the unlit one's plot by its health, then the lit one after the replay: down at once?
    for n in("e1",):
        b=near("BuildingHealth",*pl[n],5)[0]; R_("call %s BuildingHealth.Collapse %.2f,%.2f,%.2f"%((b[0],)+tuple(b[1])),"wait .4","shot ef_f"); print("broken",n,ef(st("ef_f")))
    sheet(["ef_a","ef_c","ef_d","ef_f"],"hold_ef.jpg",c=2); logs_(L)
def hit(n):
    # the hit goes to the building's own collider, found under it
    b=min(near("BuildingHealth",pl[n][0],pl[n][1]+3,3),key=lambda q:abs(q[1][0]-pl[n][0])+abs(q[1][2]-pl[n][1]-3))[0]; l=[q for q in R_("inspect "+b)[0].lines if "BuildingHealthHitRelay" in q]; c=re.search(r"#-?\d+",l[0]).group(0); R_("call %s GameObject.SendMessage Hit 1000"%c,"wait .5")
if mode=="burn":
    L=Tail(); hit("e2"); print("unlit one hit",ef(st("bu_0"))); R_(probe("Stand",pl["y"][0]+6,pl["y"][1]-6,30),"wait .5"); print(said(R_(Z+"Burn %.1f %.1f 30"%tuple(pl["y"]),"wait .7","shot bu_a")[0])); print("own",ef(st("bu_a")))
    watch(); R_(*to(64),"wait 1"); print("in it",ef(st("bu_b"))); time.sleep(6); print("in it",ef(st("bu_c"))); R_("shot bu_c"); esc(); time.sleep(.8); print("on",on_(),"after",ef(st("bu_e")))
    hit("e1"); print("lit one hit",ef(st("bu_f"))); R_("shot bu_f")
    for k in range(4): time.sleep(4); print("  ",ef(st("bu_%d"%k)))
    R_("shot bu_g"); sheet(["bu_a","bu_c","bu_f","bu_g"],"hold_bu.jpg",c=2); logs_(L)
if mode=="eye":
    L=Tail(); at=j["at"]; watch(); n=[]
    for k in("lit","gone","y1","y2"): R_(*to(at[k]+.02,"true"),"wait 1","shot rep_"+k,"wait .2"); n.append("rep_"+k)
    R_(*to(at["y2"],"true"),"wait .5"); print("fires in the replay",[(q[0],[round(v) for v in q[1]]) for q in near("FireParticle",ox,oz,60)][:12]); esc(); time.sleep(1); print("on",on_()); shots(f,n)
    from PIL import Image,ImageDraw
    o=Image.new("RGB",(1920,1080*1)); 
    for i,k in enumerate(("lit","gone","y1","y2")):
        for r,p in enumerate(("run_","rep_")): o.paste(Image.open(f/(p+k+".png")).convert("RGB").resize((480,270),Image.LANCZOS),(i*480,r*270))
    for i,k in enumerate(("y1","y2")):
        for r,p in enumerate(("run_","rep_")): o.paste(Image.open(f/(p+k+".png")).convert("RGB").crop((0,540,960,1080)).resize((480,270)),(i*960+r*480,540))
    a=Image.open(f/"rep_y2.png").convert("RGB").crop((600,0,1080,270)); o.paste(a,(0,810)); o.paste(Image.open(f/"run_y2.png").convert("RGB").crop((600,0,1080,270)),(480,810)); o.save("C:/ForestCopies/t56/hold_eye.jpg",quality=85); logs_(L)
