# T-1670 (13 with the places read from the picture): a run with Esc, OPTIONS, FIELD OF VIEW dragged by the real mouse, GRAPHICS, BACK
import threading
SID="e2e-6-pause"; o=R28.options(r); fov0=o.fov(r); show("own field of view",fov0); g.run("destroy "+h_) if (h_:=(re.search(r"#-?\d+","\n".join(l for l in g.run("find FireBuilt",errors_ok=True)[0].lines if "(648." in l)) or [None])[0]) else None
def esc(r,out): K("01",1.2); show("menu",S.lib(r).paused_menu(r))
def opt(r,out): r.real("click",0.1,216,547); g.run("wait 1"); o.turn(r,"display")
def drag(r,out):
    x0,_,x1,y=o.slider(r); w=x1-x0; out["bar"]=[x0,x1,y]
    th=threading.Thread(target=lambda: r.real("drag",0.1,round(x0+w*.9),round(y),round(x0+w*.2),round(y),7)); th.start(); time.sleep(1.2)
    for i in (1,2,3): S.moment(r,out,"drag%d"%i,("%s Fov"%o.PREFS,)); 
    th.join(); g.run("wait 0.5")
def graph(r,out): r.real("click",0.1,403,131); g.run("wait 1"); show(o.seen(r,o.root(r)+o.ROOM+"Graphics"))
def back(r,out): r.real("click",0.1,132,1001); g.run("wait 1.2"); show("menu after BACK",o.is_open(r)); r.shot("after-back"); K("01",1); show("menu after Esc",S.lib(r).paused_menu(r)); o.reset_fov(r,fov0); o.shut(r); g.run("set %s Fov %.3f"%(o.PREFS,fov0),"set %s %.3f"%(R28.LENS,fov0))
r.undo("set %s Fov %.3f"%(o.PREFS,fov0),"set %s %.3f"%(R28.LENS,fov0))
out=S.film(r,SID,[(1.5,esc,"list"),(4,opt,"options"),(8,drag,"dragged"),(20,graph,"graphics"),(25,back,"shut")],state={"hands":True})
show({k:(round(v["t"],2),v["more"]) for k,v in out["at"].items()}); show([l[-140:] for l in out["said"] if "card" in l or "pause" in l or "Warn" in l]); show("field of view now",o.fov(r),g.get(*R28.LENS.split(" ")))
