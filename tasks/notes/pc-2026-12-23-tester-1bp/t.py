"""session helpers over h.py: B(cmds) values, mk(id,pre,mode), L(p,pat), FD(), death(), wait_game()"""
from h import *
import shutil
C=os.path.dirname(q.DIR); ST=os.path.join(C,"savestates"); SEG=os.path.join(C,"segments")
MD="BepInEx_Manager OverlayPlugin._host._modules[%s]"; PM=MD%"practice"; SM=MD%"savestates"; DM=MD%"deaths"
pos=lambda: os.path.getsize(q.LOG)
def Q(*c,t=60): R(list(c),t)
def tail(c,n=600,t=120): return R(list(c),t)[-n:]
NOISE=re.compile(r"Bridge #|^Pathfinding: graph update q|^Perf |^System:|^Frame |^cameras:|^Bridge:|^Load timing: act")
def L(p,pat="",n=40,w=230):
    ls=[l.split("] ",1)[-1].strip() if False else l.strip() for l in q.log_since(p).splitlines()]
    ls=[l[l.find("]")+1:].strip() if l.startswith("[") else l for l in ls]
    ls=[l for l in ls if l and not NOISE.search(l) and re.search(pat,l)]
    return "\n".join(l[:w] for l in ls[-n:])
FD=lambda: G("static:UnityEngine.Time fixedDeltaTime")
def P3(): return [float(x) for x in P().strip("()").split(",")]
def spotfile(i,name,at,mode=None,yaw=0,start="event first-input",end="zone 428.00 78.48 -4.00 4.00",extra=""):
    t="[segment]\nid       = %s\nname     = %s\ncategory = zz\nspawn    = %.2f %.2f %.2f %.2f 0.00\n"%(i,name,at[0],at[1],at[2],yaw)
    if mode: t+="restore  = %s\n"%mode
    t+=extra+"start    = %s\nend      = %s\nsplit    = Finish\n"%(start,end)
    open(os.path.join(SEG,"zz-%s.txt"%i),"w").write(t)
def mk(i,pre=(),mode=None,**k):
    """capture here (after pre) as the start state of a new spot i"""
    f=os.path.join(ST,"zc.fosave")
    if os.path.exists(f): os.remove(f)
    t=R(list(pre)+["capture zc"],200)
    n=os.path.join(ST,"zc.fosave"); assert os.path.exists(n),t[-800:]
    shutil.copy(n,os.path.join(ST,"segments",i+".fosave")); spotfile(i,"zz "+i,P3(),mode,**k); R(["call %s.Reload"%PM]); return t
def ondeath(v): return tail(["set %s._choiceCfg.Value %s"%(DM,v)],120)
def die(): return R(["setting game.godmode off","set static:Cheats GodMode false","call player PlayerStats.Hit 1000 true Physical"])
def act(t=60):
    e=time.time()+t
    while time.time()<e:
        try: s=R(["get static:TheForest.Utils.LocalPlayer ScriptSetup.pmControl.ActiveStateName"],20)
        except SystemExit: s=""
        if '= "' in s: return True
        time.sleep(.5)
    return False
def W_(p,pat,t=30):
    e=time.time()+t
    while time.time()<e:
        if L(p,pat): return True
        time.sleep(.2)
    print("NOT SEEN in %ds: %s"%(t,pat)); return False
def go(i,t=60):
    """restart spot i (waits idle), then W once so the hold ends"""
    p=pos(); Q("restart "+i,t=t); key("11",.15); return p
def u(x,y,n=None,w=1100,b="left"):
    """click at a place of an 1100-wide shot; n = shot after it"""
    click(x*1920/1100.,y*1920/1100.,b); time.sleep(.3)
    if n: S(n,w=w)
def sheet(ns,o="c",cols=2,w=640):
    ims=[Image.open(SH+"/%s.jpg"%n) for n in ns]; h=ims[0].height*w//ims[0].width
    im=Image.new("RGB",(cols*w,-(-len(ims)//cols)*h))
    for k,a in enumerate(ims): im.paste(a.resize((w,h)),((k%cols)*w,(k//cols)*h))
    im.save(SH+"/%s.jpg"%o)
