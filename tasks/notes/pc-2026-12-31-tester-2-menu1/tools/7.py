t0=time.time()
r.g.run("tab close","call static:ForestOverlay.Game.MenuClose IfOpen","wait 0.8")
L.open_line(r); L.put(r,"do undo paint"); show("undo with no paint, line says",L.state(r)); r.g.run("call %s false"%L.path(r,"Enter"),"wait 0.3"); r.shot("undo-none"); L.close(r)
show(list(o.TABS)); done=False; o.open_options(r)
for pg in o.TABS:
    if done: break
    o.turn(r,pg); n=o.names(r)
    for nm,i in list(n.items())[-3:]:
        try: o.open_list(r,i)
        except P.NotRead: continue
        side,cnt=o.of(r,"_dd._coverSide"),o.of(r,"_dd._pick.Count"); show(pg,nm,"side",side,"count",cnt)
        if side=="1":
            ch=o.choices(r); r.shot("up-1"); g=lambda: [o.of(r,f) for f in ("_dd._pick.Count","_dd._coverSide","_dd.MenuRect.y","_dd.MenuRect.yMax","_dd.Box.y")]
            show(ch,g()); r.real("key",0.1,{"h":"23","l":"26","m":"32","o":"18","u":"16","e":"12","n":"31"}.get(ch[-1][0].lower(),"12"),0.06); r.g.run("wait 0.5"); r.shot("up-2"); show(o.choices(r),g()); done=True
        r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll","wait 0.3")
        if done or time.time()-t0>70: done=True; break
o.shut(r); show("s",round(time.time()-t0))
