import re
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
