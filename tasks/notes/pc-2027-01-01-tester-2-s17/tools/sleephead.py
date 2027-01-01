import re,time
s=r.shared("practice_page"); m=r.shared("pages"); T=r.shared("20_typed_line"); L=r.shared("line"); C=r.shared("controls")
def at(mod,f): return "%s %s.%s"%(e2e.PLUGIN,r.g.mod(mod),f)
def G(mod,f): return r.g.get(e2e.PLUGIN,r.g.mod(mod)+"."+f).strip('"')
def fr(n): return m.take(r,n,1)
def find(n,text,last=True,part=False):
    f=fr(n); w=s.pages_words(text)
    x=[t[0].ink for t in f.texts() if (w in s.pages_words(t[0].text) if part else s.pages_words(t[0].text)==w)]
    show(n,"'%s' found %d"%(text,len(x)), [tuple(round(v) for v in i) for i in x][:6])
    return (x[-1] if last else x[0]) if x else None
def clk(n,text,dx=None,last=True):
    i=find(n+"-b",text,last)
    if not i: return False
    r.real("click",0.1,int(i[0]+(i[2]/2 if dx is None else i[2]+dx)),int(i[1]+i[3]/2)); r.g.run("wait 0.6"); show(r.folder/(r.shot(n)+".png")); return True
def K(code,w=0.5): r.real("key",0,code,0.06); r.g.run("wait %g"%w)
anyopen=lambda: r.g.get("static:ForestOverlay.Core.Dropdown","AnyOpen")
w=P.load_file(e2e.ROOT/"tests"/"rounds"/"01_run_menus.py","r1h"); g=r.g; r.window(*m.BIG)
def errs(k): return [l[:230] for l in r.said(k).splitlines() if ("[Error" in l or "Exception" in l or "[Warning" in l) and "SteamAPI" not in l]
def texts(n): return [t[0].text.strip() for t in fr(n).texts() if t[0].text.strip()]
OPEN=lambda: G("commandline","PanelOpen")
def shut(): g.run("tab close",*(["call %s %s.TogglePanel"%(e2e.PLUGIN,g.mod("commandline"))] if OPEN()=="True" else []),"wait 0.4",errors_ok=True)
def ent(t): L.open_line(r); L.put(r,t); g.run("call %s %s.Enter false"%(e2e.PLUGIN,g.mod("commandline")),"wait 0.6",errors_ok=True)
DH="static:ForestOverlay.Game.DeathHooks"; LN="call %s %s.TogglePanel"%(e2e.PLUGIN,g.mod("commandline")); LP="static:TheForest.Utils.LocalPlayer"
def cur(): return [e2e.parse_value(b_.lines[0]) for b_ in g.run("get static:UnityEngine.Input mousePosition","get static:UnityEngine.Cursor visible","get static:UnityEngine.Cursor lockState")]
CF=e2e.CONFIG/"commands.txt"
M=r.shared("38_hit_broken"); S=M.side(r); BB=M.built(r); A_,B_,C_=M.A,M.B,M.C
def ghosts(near=60):
    """[(handle, name, x, z)] of the unfinished blueprints, where the game keeps what finishes them"""
    o=[]
    for l in g.run("type Craft_Structure %d max=20"%near,errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+)",l); a=S.PLACE.search(l)
        if h and a: o.append((h.group(1),h.group(2),float(a.group(1)),float(a.group(3))))
    return o
def up(kind,x,z,back=9,reach=6,half=2):
    """put up and finished where it really lies: its own place, or None. `half`: half the length of a wall or gate"""
    was={q[1:] for q in ghosts()}
    g.run(BB.probe("Stand",x,z-4,0),"wait 0.5",BB.probe("Make",kind),"wait 0.5",BB.probe("Aim",x,z,half),"wait 0.2",errors_ok=True,timeout=60)
    a=[BB.said(q)[:90] for q in g.run(BB.probe("Place"),BB.probe("Stand",x,z-back,0),"wait 1.1",errors_ok=True,timeout=60)[:1]]; new=[q for q in ghosts() if q[1:] not in was]
    if not new: show(kind,"no blueprint",a,ghosts()); return None
    h,n,gx,gz=new[0]; b_=g.run(BB.probe("Build",gx,gz,2),"wait 2",errors_ok=True,timeout=60)[0]; show(kind,a,"lies at",(gx,gz),"wanted",(x,z),BB.said(b_)[:160],"left",len(ghosts())-len(was)); return gx,gz
U=r.shared("29_used_heard"); R28=r.shared("28_screen_menus"); MID=(0.2,0.1,0.8,1.0)
CAM="get static:UnityEngine.Camera main.transform.%s"
def nums(b_): return [float(v) for v in re.findall(r"-?\d+(?:\.\d+)?(?:E-?\d+)?"," ".join(b_.lines).split("=",1)[-1])[:3]]
def tr(out,name,sec,gap=0.05,lines=()):
    """the run's clock, the camera's place and turn, over `sec` seconds"""
    o=[]; end=time.time()+sec; g.run(*lines) if lines else None
    while time.time()<end:
        b_=g.run(*([S.elapsed(r),CAM%"position",CAM%"eulerAngles","wait %.2f"%gap]*10),errors_ok=True,timeout=60)
        o+=[(S.number(b_[i]),nums(b_[i+1]),nums(b_[i+2])) for i in range(0,40,4)]
    out.setdefault("tr",{})[name]=o
def rtr(t0,sec,gap=0.05):
    """the same from the replay, played at 1x from t0"""
    RC=S.runner(r); o=[]; g.run(*S.stand(r,t0)); g.run("call %s._clock.TogglePause"%RC)
    end=time.time()+sec
    while time.time()<end:
        b_=g.run(*(["get %s._clock.T"%RC,"get %s._replayCam.Camera.transform.position"%RC,"get %s._replayCam.Camera.transform.eulerAngles"%RC,"wait %.2f"%gap]*10),errors_ok=True,timeout=60)
        o+=[(S.number(b_[i]),nums(b_[i+1]),nums(b_[i+2])) for i in range(0,40,4)]
    S.hold(r); return o
def shakes(tr,lim=0.15):
    """[(clock, degrees to the reading before, metres)] where the view jumps"""
    o=[]
    for a,b_ in zip(tr,tr[1:]):
        if None in (a[0],b_[0]) or len(a[2])<3 or len(b_[2])<3: continue
        d=max(abs((p-q+180)%360-180) for p,q in zip(a[2],b_[2])); z=max(abs(p-q) for p,q in zip(a[1],b_[1]))
        if d>lim or z>0.03: o.append((round(b_[0],2),round(d,2),round(z,3)))
    return o
BSID="e2e-s9-bend2"; x=r.shared("replays"); out=S.known(r,BSID); RC=S.runner(r)
q=((out or {}).get("bush") or [None])[0]; t1=out["at"]["bush-in"]["t"] if out else 0
def tog(): g.run("call %s._clock.TogglePause"%RC)
def clock(): return S.number(g.run("get %s._clock.T"%RC)[0])
def bend():
    """the bush's own bend: each numeric field of its touchBendingCollisionGS nearest him"""
    o=[h for h,a in S.nearest(r,"touchBendingCollisionGS",60) if e2e.dist(a,q)<2]
    return [re.sub(r"\s+"," "," ".join(g.run(*["get %s touchBendingCollisionGS.%s"%(h,f) for f in ("left","timer","easingControl")],errors_ok=True)[i].lines)).split("=")[-1].strip()[:12] for h in o[:1] for i in range(3)]
def own(n): g.run("tp %.2f %.2f %.2f 270"%(q[0]+6,q[1]+1.5,q[2]),*S.tilt(10),"wait 2.5"); r.shot(n); return len([1 for h,a in S.nearest(r,"BushDamage",12) if e2e.dist(a,q)<1])
R33=r.shared("33_fires_food"); FA=R33.A
def stat():
    h=re.search(r"#-?\d+","\n".join(g.run("type GameStats 5000 all")[0].lines)); h=h.group(0) if h else None
    return [S.value(v) if not v.error else "ERR" for v in g.run("get %s GameStats._stats._cookedFood"%h,"get %s GameStats._stats._burntFood"%h,errors_ok=True)]
def drawn(tag):
    to=r.folder/("dr-%s.txt"%tag); g.run(BB.probe("Drawn",*FA,1.2,to),errors_ok=True)
    from collections import Counter
    return Counter(l.split("|")[3][:44] for l in open(str(to),encoding="utf-8") if len(l.split("|"))>8)
def view_(bk=3,pt=58): g.run(*BB.look_at(*FA,back=bk),*S.tilt(pt),"wait 1")
def pots(): return BB.of(r,"CookStew",*FA)
def potinfo():
    o=[]
    for h,a in pots():
        c=re.search(r"#-?\d+"," ".join(g.run("get %s CookStew._cookController"%h)[0].lines).split("=",1)[-1]).group(0)
        v=[S.value(q) if not q.error else "ERR" for q in g.run("get %s Cook._startTime"%c,R33.NOW,"get %s Cook.CurrentStatus"%c,"get %s Transform.childCount"%c,"get %s Cook._doneTime"%c,errors_ok=True)]
        o.append((h,c,"age",round(S.number(g.run(R33.NOW)[0])-float(v[0]),1),v[2],"doneTime",v[4],"children",v[3]))
    return o
def put_pot():
    E_=r.shared("side_by_side"); g.run(E_.add(142,1),E_.equip(142),"wait 2","set %s Inventory.RightHand.ActiveBonus CleanWater"%LP,errors_ok=True); view_(); g.run("press Craft 5","wait 1.5"); return len(pots())
def ingredient(rotate=False): g.run(*(["press Rotate 5","wait 0.6"] if rotate else []),"press Craft 5","wait 0.8")
# T-2860: the pots lying near the fire, the pot's own clock, and waits by the game's time
import gzip
def now_(): return S.number(g.run(R33.NOW)[0])
def lying(near=3):
    """every pot pickup within `near` m of the fire, active or not: name, place, switched off or not"""
    o=[]
    for l in g.run("type PickUp 60 all max=80",errors_ok=True)[0].lines:
        a=S.PLACE.search(l)
        if "Pot" in l and a and ((float(a.group(1))-FA[0])**2+(float(a.group(3))-FA[1])**2)**.5<near: o.append(re.sub(r"\s+"," ",l.strip())[:110])
    return o
def clock_():
    """[now, start, done, age, status] of each pot on the fire"""
    o=[]
    for h,a in pots():
        c=re.search(r"#-?\d+"," ".join(g.run("get %s CookStew._cookController"%h)[0].lines).split("=",1)[-1]).group(0)
        q=g.run(R33.NOW,"get %s Cook._startTime"%c,"get %s Cook._doneTime"%c,"get %s Cook.CurrentStatus"%c,"get %s Transform.childCount"%c,errors_ok=True); v=[S.value(w_) for w_ in q]
        o.append([round(float(z),1) for z in v[:3]]+["age",round(float(v[2])+float(v[0])-float(v[1]),1),v[3],"children",v[4]])
    return o
def said_(mk): return [l.split("] ",1)[-1][:200] for l in r.said(mk).splitlines() if "FoodKeeper" in l or "[Error" in l or ("[Warning" in l and "SteamAPI" not in l)]
def done_by(t0,limit=60):
    """waits until the pot's status is no longer Cooking: the seconds of the game's time since t0"""
    end=time.time()+limit
    while time.time()<end:
        c=clock_()
        if c and c[0][5]!="Cooking": return round(c[0][0]-t0,1),c
        g.run("wait 0.5")
    return None,clock_()
def litfire():
    if not BB.of(r,"Fire2",*FA): BB.must(r,"Fire",*FA)      # the clean state holds the fire of piece 1 already
    if BB.lit(r,*FA)!="True": BB.light(r,*FA)
    g.run("wait 1"); show("fires",len(BB.of(r,"Fire2",*FA)),"lit",BB.lit(r,*FA))
def again_(sid): mk=r.mark(); g.run("restart "+sid,timeout=300); return mk
SPOT="e2e-t2860-fire"      # a start with the lit fire and no pot, and a run of it
def spot():
    def ready(r): litfire(); g.run(R33.home(r)); return []
    return S.film(r,SPOT,[(1.5,lambda r,out:g.run(*BB.look_at(*FA,back=3)),None),(0,BB.seen("fire",*FA,3),None),(0,("wait 14",),None),(0,BB.seen("late",*FA,3),None)],state={"hands":True,"prepare":ready})
def move_(): g.run("release all","axis Vertical -1 0.3","wait 0.6",errors_ok=True)   # out of the wait for the first move
def above(tag):
    """the replay's free camera over the fire, a picture"""
    FC=RC+"._replayCam"; S.view(r,"Free"); g.run("set %s._pos %.2f,%.2f,%.2f"%(FC,FA[0]-1.8,95.6,FA[1]),"set %s._yaw 90"%FC,"set %s._pitch 55"%FC,"wait 0.8"); pic(tag)
def clock_():
    """[now, start, done, age, status] of each pot on the fire, by its Cook: a done stew has no CookStew switched on any more"""
    o=[]
    for c,a in BB.of(r,"Cook",*FA):
        q=g.run(R33.NOW,"get %s Cook._startTime"%c,"get %s Cook._doneTime"%c,"get %s Cook.CurrentStatus"%c,"get %s Transform.childCount"%c,"get %s GameObject.name"%c,errors_ok=True); v=[S.value(w_) for w_ in q]
        o.append([round(float(z),1) for z in v[:3]]+["age",round(float(v[2])+float(v[0])-float(v[1]),1),v[3],"children",v[4],str(v[5])[:24]])
    return o
def fires_(): return [re.sub(r"\s+"," ",l.strip())[:120] for l in g.run("type Fire2 60 all max=20",errors_ok=True)[0].lines if "640.0" in l]
import shutil
CS=r.shared("05_clock_start")
def full_of(sid):
    """a second spot with the same start state, its RESTART a Full load"""
    f=CS.first(r); d=e2e.CONFIG/"savestates"/"segments"; shutil.copyfile(d/(sid+".fosave"),d/(sid+"-full.fosave"))
    e2e.segments(r.context(),f.spot(sid+"-full",f.X,x.calm(r),f.Z,start="manual",more="restore  = load")); return sid+"-full"
def food_line(sid):
    p=e2e.CONFIG/"savestates"/"segments"/(sid+".fosave"); d=open(str(p),"rb").read(); d=gzip.decompress(d) if d[:2]==b"\x1f\x8b" else d
    return [l[:160] for l in d.decode("utf-8","replace").splitlines() if re.match(r"\W*food",l)][:4]
def round_(tag,sid,full=False,wait=45):
    """RESTART of it: the pot's clock in the first moments, how long after the load it is done"""
    mk=again_(sid); c=clock_(); show(tag,"first",c); g.run("wait 1"); show(tag,"+1",clock_()); t0=c[0][1] if c else now_()
    if wait: show(tag,"done, s after the load",done_by(t0,wait))
    show(tag,"way",re.findall(r"in place: done in \d+ ms|[Ff]ull load[^\r\n]{0,60}",r.said(mk))[:2],"lying",lying(),said_(mk))
r.cheats(GodMode=True,NoEnemies=False); g.run("set static:TheForestAtmosphere Instance.TimeOfDay 30")
def fams():
    o=[]
    for l in g.run("type spawnMutants 3000 max=60",errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+)",l); a=S.PLACE.search(l)
        if not h or not a: continue
        v=[S.value(q) if not q.error else "E" for q in g.run(*["get %s spawnMutants.%s"%(h.group(1),k) for k in ("sleepingSpawn","spawnInCave","allMembers.Count")],errors_ok=True)]
        if v[1]!="True" and v[2] not in ("0","E"): o.append((h.group(1),tuple(float(z) for z in a.groups()),v[0],v[2]))
    return o
SID="e2e-t1254-sleep"
def enemies(m=60):
    o=[]
    for l in g.run("type mutantScriptSetup %d max=14"%m,errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+)",l); a=S.PLACE.search(l)
        if h and a: o.append((h.group(1),h.group(2).split("/")[0],tuple(float(v) for v in a.groups())))
    return o
IX={}
def fsm(h,name):
    if h not in IX:
        q=g.run(*["get %s PlayMakerFSM[%d].FsmName"%(h,i) for i in range(1,8)],errors_ok=True)
        IX[h]={(S.value(b_) or "").strip('"'):i+1 for i,b_ in enumerate(q) if not b_.error}
    return IX[h].get(name)
def read(h):
    i=fsm(h,"action_sleepingFSM"); A="get %s Animator."%h
    q=g.run("get %s Transform.parent.eulerAngles"%h,"get %s Transform.eulerAngles"%h,"get %s PlayMakerFSM[%s].ActiveStateName"%(h,i),A+"enabled","call %s Animator.GetCurrentAnimatorStateInfo 0"%h,"call %s Animator.GetBool sleepBOOL"%h,"call %s Animator.GetInteger randInt1"%h,"get %s Transform.position"%h,"get %s mutantVis.animEnabled"%h,errors_ok=True)
    v=[("ERR "+str(x.error)[:60]) if x.error else " ".join(x.lines)[-90:].split("=")[-1].split("returned")[-1].strip() for x in q]
    return dict(zip(("root","base","fsm","anim","info","sleepBOOL","rand","pos","vis"),v))
def hsh(h): 
    i=re.search(r"#-?\d+",str(g.run("call %s Animator.GetCurrentAnimatorStateInfo 0"%h)[0].lines))
    return None
def rd(tag,m=60):
    es=enemies(m); show("--",tag,len(es))
    for h,n,p in es: show("  ",n,{k:v for k,v in read(h).items()})
f=r.shared("replays").first(r)
def tail(a): return [re.sub(r"^\[\w+ *: *ForestOverlay\] ","",l) for l in a.splitlines() if re.search(r"world waits|in place: done|laid down|asleep on|held at the start|waits for",l) and "Bridge #" not in l]
def restart(tag,pre=(),pics=False,wait=4,go=True,sid=SID):
    mk=r.mark(); g.run("release all",*pre,timeout=60); t0=time.time(); g.run("restart "+sid,timeout=300); r.until("wait",lambda: f.holding(g),60); t1=time.time()-t0; g.run("wait %g"%wait)
    q=[(n.split("_")[1][:3],read(h)) for h,n,p in enemies(60)]; ok=sum(v["vis"][:4]=="True" for n,v in q)
    if pics or ok<5: pic(tag)
    a=r.said(mk); show(tag,"holding after %.1f s"%t1,"animEnabled",ok,"of",len(q),[(n,v["base"][4:10],v["rand"],v["vis"][:5],v["fsm"][:8]) for n,v in q])
    show("   wait |",[k for k in ("world waits",) if k in a],"stopped" if g.get("static:UnityEngine.Time","timeScale")[:1]=="0" else "runs")
    if go:
        show("   wait fsm",[v["fsm"] for n,v in q])
        m2=r.mark(); g.run("axis Vertical -1 0.3","wait 5"); pic(tag+"-run") if pics else None
        show("   log |",re.findall(r"positions:.*",r.said(m2))[:1])
        show("   run turns",[(n.split("_")[1][:3],read(h)["base"][4:10]) for h,n,p in enemies(60)])
    show("   errors",errs(mk)[:3])
SID="e2e-1179-camp"; c10=r.shared("10_enemies_deaths"); c5=r.shared("05_clock_start")
