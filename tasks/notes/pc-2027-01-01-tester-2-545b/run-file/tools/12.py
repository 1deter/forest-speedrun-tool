import re
DH="static:ForestOverlay.Game.DeathHooks"; LN="call %s %s.TogglePanel"%(e2e.PLUGIN,g.mod("commandline"))
def cur(): return [e2e.parse_value(b_.lines[0]) for b_ in g.run("get static:UnityEngine.Input mousePosition","get static:UnityEngine.Cursor visible","get static:UnityEngine.Cursor lockState")]
g.run(LN,"wait 0.5"); r.real("hover",0,60,60); g.run("wait 0.3"); show("line",OPEN(),cur()); k=r.mark(); n=int(g.get(DH,"Deaths")); g.run("call player PlayerStats.Hit 500 true Physical","wait 5",errors_ok=True); show("deaths",int(g.get(DH,"Deaths"))-n)
r.until("the title",lambda: not e2e.in_game(g),45); g.run("wait 4"); show("at the title; pointer",cur(),"line open",OPEN()); r.shot("7-2")
L.close(r); g.run("wait 1"); show("line open",OPEN()); r.real("hover",0.2,400,300); show("moved",cur()); r.shot("7-title"); r.real("click",0.2,300,658); g.run("wait 1.5"); r.shot("7-click"); show([l.split("] ",1)[-1][:200] for l in r.said(k).splitlines() if ("Death (" in l or "Cursor:" in l)],errs(k))
