R41=P.load_file(__import__("glob").glob(str(e2e.ROOT/"tests"/"rounds"/"41*.py"))[0],"r41h"); opt=R41.PAUSE_MENU+"Panel - Main/Button - Options"
if R41.panels(r)[:2]==["True","False"]: R41.click(r,opt,1.5)
h=re.search(r"#-?\d+",g.run('find "Button - Back"')[0].lines[0]).group(0); t_=[re.sub(r"\s+"," ",l.strip()) for l in g.run("inspect %s 1"%h)[0].lines]; show(t_[:20])
cs=[("UIButton",0),("UIPlayTween",0),("UIPlayTween",1),("UIKeyNavigation",0),("ActionTriggerEvent",0)]
def sw(v): return [b_.error for b_ in g.run(*["set %s %s%s.enabled %s"%(h,c,"[%d]"%i if i else "",v) for c,i in cs],errors_ok=True)]
show("panels",R41.panels(r),"off",sw("false"))
i=find("b5-page","BACK") if 0 else None
pic("b5-page"); mk=r.mark()
g.run('call %s GameObject.SendMessage OnClick'%h,"wait 1"); show("BACK's own click, panels",R41.panels(r))
g.run("press Esc","wait 1.5"); show("after Esc, list / options / overlay",R41.panels(r),"paused",[S.value(v) for v in g.run("get static:TheForest.Utils.LocalPlayer Inventory.CurrentView","get static:UnityEngine.Time timeScale")])
[show(l[:220]) for l in r.said(mk).splitlines() if "PauseEntry" in l]; pic("b5-after"); show("on again",sw("true"))
g.run("press Esc","wait 1.5"); show("Esc again",R41.panels(r)); mk=r.mark(); pic("b5-again"); g.run("press Esc","wait 1.5"); show("Esc",R41.panels(r)); [show(l[:160]) for l in r.said(mk).splitlines() if "PauseEntry" in l]
if R41.panels(r)[0]=="True": g.run("press Esc","wait 1.2")
show("end",R41.panels(r),S.value(g.run("get static:TheForest.Utils.LocalPlayer Inventory.CurrentView")[0]))
