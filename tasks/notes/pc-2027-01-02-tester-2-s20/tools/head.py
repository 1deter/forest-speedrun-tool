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
w=P.load_file(e2e.ROOT/"tests"/"rounds"/"01_run_menus.py","r1h"); g=r.g; r.window(*m.BIG) if not globals().get("KEEP") else None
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
S=r.shared("side_by_side"); x=r.shared("replays"); BB=r.shared("buildings"); F=x.first(r)
def rx(pat,l): 
    q=re.search(pat,"\n".join(l)); return q.group(1) if q else None
def ids(names,n=320):
    o={}
    for i,b_ in enumerate(g.run(*["get static:TheForest.Items.ItemDatabase Items[%d]._name"%i for i in range(n)],errors_ok=True)):
        v=(S.value(b_) or "").strip('"') if not b_.error else ""
        if re.search(names,v,re.I): o[i]=v
    return {v:S.value(g.run("get static:TheForest.Items.ItemDatabase Items[%d]._id"%i)[0]) for i,v in o.items()}
def thrower():
    """(root, anim events, holder) of the nearest multi-thrower"""
    near=lambda k:(S.nearest(r,k,80) or [(None,None)])[0][0]
    return near("MultiThrowerBuilt"),near("rockThrowerAnimEvents"),near("MultiThrowerItemHolder")
def raw(sid):
    import gzip
    p=x.files(r).runs(sid)[-1]; d=open(str(p),"rb").read(); return (gzip.decompress(d) if d[:2]==b"\x1f\x8b" else d).decode("utf-8","replace").splitlines()
w17=P.load_file(e2e.ROOT/"tests"/"rounds"/"17_practice_online.py","r17h"); p=w17.lib(r); xf=p.files(r)
def words(n): show(n,[t[0].text.strip() for t in fr(n).texts() if t[0].text.strip()][:90])
def onl(): return w17.where(r,w17.MINE) is not None
six=r.shared("06_timer")
def res(n=30): 
    c=[]
    for q in g.run(*["get %s %s._resCells[%d].text"%(e2e.PLUGIN,g.mod("runresults"),i) for i in range(n)],errors_ok=True): c.append("" if q.error else S.value(q).strip('"'))
    return [c[i:i+5] for i in range(0,n,5) if any(c[i:i+5])]
def closeres(): g.run("call %s %s.CloseResults"%(e2e.PLUGIN,g.mod("runresults")),"wait 0.5",errors_ok=True)
def long_(sid,stall):
    six.place(r,sid); g.run("axis Vertical 1 0.5","wait 0.55")
    while stall>0: d=min(15,stall); g.run("wait %.2f"%d); stall-=d
    six.finish(r,sid)
def table(n):
    f=fr(n); t=[x_[0].text.strip() for x_ in f.texts() if x_[0].text.strip()]; i=t.index("SPLIT") if "SPLIT" in t else 0; return t[i:]
def sel():
    q=g.run("get %s %s._selected.Id"%(e2e.PLUGIN,g.mod("practice")),errors_ok=True)[0]; return "none" if q.error else S.value(q)
def onpage(n): show(n,"page",p.field(r,"_page"),"on",p.field(r,"_onId"),"sel",sel(),"first",p.field(r,"_onFirst"))
import re
from PIL import Image, ImageStat, ImageChops
sb=r.shared("side_by_side"); x=r.shared("replays"); d=r.shared("14_cave_doors"); RU=sb.runner(r); TOG="call %s._clock.TogglePause"%RU
TM="static:UnityEngine.Time"
def lum(n): return [round(v,1) for v in ImageStat.Stat(Image.open(r.folder/(n+".png")).convert("RGB")).mean]
def diff(a,c):
    i=[Image.open(r.folder/(n+".png")).convert("RGB") for n in (a,c)]; return [round(v,2) for v in ImageStat.Stat(ImageChops.difference(*i)).mean]
def st():
    q=g.run("get %s._clock.T"%RU,"get %s._lightBehind"%RU,"get %s timeScale"%TM,"get %s time"%TM,"get static:ForestOverlay.Game.WorldPace Silent",errors_ok=True)
    return dict(zip(("T","behind","scale","time","silent"),[sb.value(y) or y.error for y in q]))
def md(): return [round(float(g.get(TM,q)),4) for q in ("maximumDeltaTime","fixedDeltaTime","timeScale")]
def sh(n):
    a=st(); r.shot(n); show(n,"RGB",lum(n),a); return a
def switches(m): return [l.split("] ",1)[-1][:120] for l in r.said(m).splitlines() if "cave switch at" in l or "Exception" in l or "[Error" in l]
def jump(t,most=9):
    """the jump, then timeScale read every frame or so, in the game's own real time"""
    tr=[]; b0=g.run("get %s realtimeSinceStartup"%TM,"set %s._clock.T %.3f"%(RU,t),"set %s._camSnap true"%RU)[0]; z=float(sb.value(b0)); end=time.time()+most; sil=set()
    while time.time()<end:
        q=g.run(*(["get %s realtimeSinceStartup"%TM,"get %s timeScale"%TM,"get static:ForestOverlay.Game.WorldPace Silent"]*8),errors_ok=True,timeout=30)
        for i in range(0,24,3): tr.append((round(float(sb.value(q[i]))-z,2),float(sb.value(q[i+1])))); sil.add(sb.value(q[i+2]))
        if len(tr)>24 and all(v[1]==0 for v in tr[-16:]) and tr[-1][0]>1: break
    out=[tr[0]]
    for a,c in zip(tr,tr[1:]):
        if a[1]!=c[1]: out.append(c)
    show("scale changes (s after the jump, scale):",out,"last reading",tr[-1],"readings",len(tr),"silent",sil); return tr
import ctypes, sys as _s
from ctypes import wintypes
_s.path.insert(0,str(e2e.ROOT/"scripts")); import sendinput as SI
u=SI.user32; hw=SI._game_window(); o4=r.shared("41_game_options")
def winst(tag):
    a=wintypes.RECT(); u.GetWindowRect(hw,ctypes.byref(a)); st=u.GetWindowLongW(hw,-16)&0xffffffff
    sc=[g.get("static:UnityEngine.Screen",q) for q in ("width","height","fullScreen")]
    show(tag,"rect",(a.left,a.top,a.right,a.bottom),"caption",bool(st&0xC00000==0xC00000),"min",bool(u.IsIconic(hw)),"front",u.GetForegroundWindow()==hw,"Screen",sc,"borderless",g.get(e2e.PLUGIN,g.mod("displaymode")+"._borderless.Value"))
def combo(a,b_):
    u.keybd_event(a,0,0,0); time.sleep(0.08); u.keybd_event(b_,0,0,0); time.sleep(0.08); u.keybd_event(b_,0,2,0); time.sleep(0.08); u.keybd_event(a,0,2,0)
def grab(n):
    if u.GetForegroundWindow()!=hw: show(n,"not in front, no picture"); return
    from PIL import ImageGrab
    r_=wintypes.RECT(); u.GetWindowRect(hw,ctypes.byref(r_)); im=ImageGrab.grab((r_.left,r_.top,r_.right,r_.bottom),all_screens=True); im.resize((im.width//3,im.height//3)).convert("RGB").save(r.folder/(n+".png")); show(r.folder/(n+".png"))
DD="static:ForestOverlay.Core.Dropdown _open."
def ds(tag=""):
    """the open list: first row shown, rows, lit row, bar held, its place on the screen"""
    k=["_pick.Window.First","_pick.Count","_pick.Cursor","_pick.UserLit","_barHeld","_listScreen","_pick.Query"]
    o={q.split(".")[-1]:(None if a.error else S.value(a)) for q,a in zip(k,g.run(*["get "+DD+q for q in k],errors_ok=True))}
    o["open"]=anyopen(); show(tag,o); return o
def cr(out,n,box,w=900):
    i=Image.open(r.folder/(n+".png")).convert("RGB").crop(tuple(int(v) for v in box)); i=i.resize((w,int(i.height*w/i.width)),Image.LANCZOS); i.save(r.folder/(out+".jpg"),quality=85); show(r.folder/(out+".jpg"),i.size)
from PIL import Image
EVN=lambda: [q.lines[0][-60:] if q.lines else q.error for q in g.run("get %s %s._selected.Checkpoints[0].EventName"%(e2e.PLUGIN,g.mod("practice")),errors_ok=True)]
import threading
def box_():
    q=S.value(g.run("get "+DD+"_listScreen")[0]); return [float(v) for v in re.findall(r"-?\d+\.\d+",q)]
def dragp(n,x1,y1,x2,y2,sec=2.0,crop=None):
    """a real drag with a picture and the list's state while the button is held"""
    th=threading.Thread(target=lambda: r.real("drag",0.1,int(x1),int(y1),int(x2),int(y2),sec)); th.start(); time.sleep(0.5+sec*0.55); o=ds(n+" held"); r.shot(n+"-h"); th.join(); g.run("wait 0.4"); o2=ds(n+" let go"); r.shot(n+"-r")
    if crop: cr(n+"-hc",n+"-h",crop,500); cr(n+"-rc",n+"-r",crop,500)
    return o,o2
def sheet(out,names,cols=3,ext=".jpg"):
    a=[Image.open(r.folder/(q+ext)).convert("RGB") for q in names]; w_=max(i.width for i in a)+6; h=max(i.height for i in a)+6; s_=Image.new("RGB",(w_*cols,h*((len(a)+cols-1)//cols)),"white")
    for k,i in enumerate(a): s_.paste(i,(k%cols*w_,k//cols*h))
    s_.save(r.folder/(out+".jpg"),quality=82); show(r.folder/(out+".jpg"),s_.size)
CB=(1210,455,1725,775)
def nm(i): return S.value(g.run("get "+DD+"_text[%s].text"%i)[0])
def lit(o): return None if o["Cursor"] is None else nm(S.value(g.run("call "+DD+"_pick.ItemOfRow "+o["Cursor"])[0]).split("returned ")[-1])
KEEP=True
def priv():
    import subprocess; from game_root import game_pids
    q=subprocess.run(["powershell","-NoProfile","-Command","(Get-Process TheForest | Where-Object {$_.Path -like 'C:\\ForestCopies\\2\\*'}).PrivateMemorySize64"],capture_output=True,text=True).stdout.split(); return [round(int(v)/1048576) for v in q]
SW="static:ForestOverlay.Game.PerfPatches"; FT="static:ForestOverlay.Game.FrameTimer"
def trip(n,hold=7):
    mk=r.mark(); g.run("tab close",*w14.AT_DOOR,timeout=60); g.run("call %s Spikes"%FT); q=g.run("press Take","wait %g"%hold,"call %s Spikes"%FT,timeout=60); i_=w14.in_cave(r); a=" ".join(q[-1].lines)
    g.run("axis Vertical -1 1.5","wait 1.7"); g.run("call %s Spikes"%FT); q=g.run("press Take","wait %g"%hold,"call %s Spikes"%FT,timeout=60); o_=not w14.in_cave(r); c=" ".join(q[-1].lines)
    ms=lambda s_: re.findall(r"(\d+(?:\.\d+)?) ms",s_)
    show("trip",n,"in",i_,ms(a)[:8],"out",o_,ms(c)[:8],"private MB",priv(),"skipped lines",r.said(mk).count("skipped a cave entry"),"clean-ups",len(re.findall(r"Load timing: UnloadUnused",r.said(mk))),errs(mk))
w14=P.load_file(e2e.ROOT/"tests"/"rounds"/"14_cave_doors.py","r14h")
