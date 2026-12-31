t0=time.time()
for size in ((2520,1080),(2400,900)):
    r.window(*size); show(size,[r.g.get("static:UnityEngine.Screen",q) for q in("width","height")]); o.open_options(r,"gameplay")
    o.turn(r,"gameplay"); o.open_list(r,42)
    G=lambda:[o.of(r,q) for q in ("_dd._pick.Count","_dd._coverSide","_dd.MenuRect.y","_dd.MenuRect.yMax")]
    show(G()); tag="ul%d"%size[1]; r.shot(tag)
    if G()[1]=="1":
        r.real("key",0.1,"12",0.05); r.g.run("wait 0.4"); show("typed e",G()); r.shot(tag+"-t"); 
        r.real("key",0.1,"31",0.05); r.g.run("wait 0.4"); show("typed en",G()); r.shot(tag+"-t2"); r.real("key",0.2,"01",0.06); r.g.run("wait 0.5"); show("ESC",any_()); break
    r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll","wait 0.2")
show("s",round(time.time()-t0))
