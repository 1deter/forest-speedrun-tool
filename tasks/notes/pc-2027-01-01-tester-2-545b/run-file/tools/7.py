import re
DH="static:ForestOverlay.Game.DeathHooks"; LN="call %s %s.TogglePanel"%(e2e.PLUGIN,g.mod("commandline"))
def cur(): return [e2e.parse_value(b_.lines[0]) for b_ in g.run("get static:UnityEngine.Input mousePosition","get static:UnityEngine.Cursor visible","get static:UnityEngine.Cursor lockState")]
L.close(r); r.cheats(GodMode=False); r.set("deaths","_choiceCfg.Value","GameDeath"); k=r.mark(); g.run(LN,"wait 0.5"); r.real("hover",0,60,60); g.run("wait 0.3")
for i in (1,2):
    n=int(g.get(DH,"Deaths")); g.run("call player PlayerStats.Hit 500 true Physical","wait 8",errors_ok=True)
    if i==1: r.until("he wakes",lambda: g.get("static:TheForest.Utils.LocalPlayer","IsInCaves")=="True",40); g.run("wait 3")
    else: r.until("the title",lambda: not e2e.in_game(g),60); g.run("wait 4")
    show("DEFAULT death",i,int(g.get(DH,"Deaths"))-n,"pointer",cur(),"line open",OPEN()); r.shot("7-%d"%i)
L.close(r); g.run("wait 1"); show("line open",OPEN()); r.real("hover",0.2,400,300); show("moved",cur()); r.shot("7-title"); r.real("click",0.2,300,658); g.run("wait 1.5"); r.shot("7-click"); show([l.split("] ",1)[-1][:200] for l in r.said(k).splitlines() if "Death (" in l or "Cursor" in l],errs(k))
