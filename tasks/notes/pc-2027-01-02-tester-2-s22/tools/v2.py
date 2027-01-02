t0=time.time(); mk=r.mark(); T_=lambda: round(C.elapsed(r),1)
def st4(): return [re.sub(r"^.* = |\s+\(\w+\)$|\"","",q.lines[0]) if not q.error else q.error for q in g.run("get %s._passengers.Status"%CM,"get %s._passengers.HasManifest"%CM,"get %s._drawingsShown.Length"%CM,errors_ok=True)]
def listpic(n,find_):
    w.open_runs(r); g.run("tab 100%","wait 1.5",errors_ok=True); f=m.take(r,n,1); show(n,[(t[0].text,[round(v) for v in t[0].ink]) for t in f.texts() if re.search(find_,t[0].text.strip())][:8]); g.run("tab close","wait 0.3",errors_ok=True); g.run("call static:ForestOverlay.Game.MenuClose IfOpen","wait 1",errors_ok=True)
listpic("v2-list0","^(DRAWING|DRAWINGS|TIMMY|PASSENGERS|HOLDING|\\d+/43|0/|\\d+ / )")
g.run("call %s Inventory.AddItem 197 1 true false null"%LP,"wait 1.2"); show("manifest in the bag",T_(),st4())
g.run("tp 173.1 84.5 627.5 0","wait 2.5"); show("beside Bus_02",st4(),"at",S.value(g.run("get player Transform.position")[0])); r.shot("v2-bus")
g.run("axis Vertical 1 1.2","wait 1.3"); tk=T_(); show("walked in",tk,st4()); r.shot("v2-bus2"); g.run("wait 1"); show("1 s on",st4())
g.run("tp -825.0 112.0 879.6 0","wait 4"); show("at the drawing",S.value(g.run("get player Transform.position")[0])); r.shot("v2-draw"); show(round(time.time()-t0),"running",C.running(r),errs(mk))
