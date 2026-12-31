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
t0=time.time(); r.window(*m.BIG)
# T-0848 Settings box
m.typed(r,"open settings keys"); f=fr("keys"); show([t[0].text for t in f.texts()][:60])
clk("reset-box","RESET ALL KEYS")
show("box texts",[t[0].text for t in fr("reset-box2").texts()][-8:], "any list", anyopen())
show("T0848 s",round(time.time()-t0)); t0=time.time()
# T-1002
r.g.run("tab close"); r.option("views.thisrun.keepdone","off"); r.option("views.thisrun.live","on")
m.typed(r,"open views"); r.g.run("set %s 1"%at("debugview","_page"),"wait 0.6")
i=find("lines","Live line")
if i:
    r.real("hover",0.2,int(i[0]+i[2]/2),int(i[1]+i[3]/2)); r.g.run("wait 1.2"); f=fr("lines-tip"); show(r.folder/"lines-tip.png")
    show([t[0].text for t in f.texts()][-6:])
    r.real("click",0.1,int(i[0]+i[2]/2),int(i[1]+i[3]/2)); r.g.run("wait 0.6"); show(r.folder/(r.shot("lines-off")+".png")); show(C.value(r,"views.thisrun.live"))
show("T1002 s",round(time.time()-t0))
