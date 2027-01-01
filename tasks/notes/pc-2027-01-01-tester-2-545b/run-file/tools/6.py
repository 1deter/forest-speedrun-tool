import re
DH="static:ForestOverlay.Game.DeathHooks"; LN="call %s %s.TogglePanel"%(e2e.PLUGIN,g.mod("commandline"))
def cur(): return [e2e.parse_value(b_.lines[0]) for b_ in g.run("get static:UnityEngine.Input mousePosition","get static:UnityEngine.Cursor visible","get static:UnityEngine.Cursor lockState")]
L.close(r); e2e.load_slot(r.context(),e2e.SLOT); g.run("wait 3"); r.cheats(GodMode=False); g.run("call static:TheForest.Utils.LocalPlayer Inventory.Equip 80 false","wait 2"); show("hand",g.get("static:TheForest.Utils.LocalPlayer","Inventory.RightHand._itemId"))
m.typed(r,"open settings deaths") if 0 else None
g.run("tab close"); r.set("deaths","_choiceCfg.Value","ReloadSave"); k=r.mark(); g.run(LN,"wait 0.5"); r.real("hover",0,60,60); g.run("wait 0.3"); show("before",cur(),OPEN())
n=int(g.get(DH,"Deaths")); g.run("call player PlayerStats.Hit 500 true Physical","wait 3"); r.until("in the game again",lambda: e2e.in_game(g),60); g.run("wait 1"); r.shot("6-a"); g.run("wait 0.3"); r.shot("6-b")
show("RESTART: deaths",int(g.get(DH,"Deaths"))-n,"pointer",cur(),"line open",OPEN(),[l.split("] ",1)[-1][:200] for l in r.said(k).splitlines() if "Death (" in l or "Cursor" in l],errs(k)); L.close(r)
