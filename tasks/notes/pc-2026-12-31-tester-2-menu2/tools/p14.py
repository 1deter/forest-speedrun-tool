t0=time.time()
show("screen",[r.g.get("static:UnityEngine.Screen",q) for q in("width","height")])
o.open_options(r)
for pg in o.TABS:
    o.turn(r,pg); n=o.names(r); out=[]
    for nn,i in list(n.items()):
        ln=" ".join(r.g.run("call %s %d"%("static:ForestOverlay.Game.OptionMenus Items",i),errors_ok=True)[0].lines)
        if "null" in ln: continue
        try: o.open_list(r,i)
        except P.NotRead: continue
        out.append((nn,i,o.of(r,"_dd._pick.Count"),o.of(r,"_dd.MenuRect.yMax") ,o.of(r,"_dd.CoverBottom"),o.of(r,"_dd._coverSide")))
        r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll","wait 0.1")
        if time.time()-t0>100: break
    show(pg,len(n),out)
    if time.time()-t0>100: break
show("s",round(time.time()-t0)); r.shot("optpage")
