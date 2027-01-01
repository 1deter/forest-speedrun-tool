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
