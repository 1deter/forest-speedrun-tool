t0=time.time()
for size in ((1280,720),(1024,768)):
    r.window(*size); o.open_options(r)
    for pg in ("graphics","gameplay","controls"):
        o.turn(r,pg); n=o.names(r); out=[]
        for nn,i in list(n.items()):
            if pg=="graphics" and i not in (16,26): continue
            if pg=="gameplay" and i<35 and i!=29: continue
            try: o.open_list(r,i)
            except P.NotRead: continue
            out.append((nn,i,o.of(r,"_dd._pick.Count"),o.of(r,"_dd.MenuRect.yMax"),o.of(r,"_dd._coverSide")))
            if out[-1][-1]=="1": r.shot("up-%d-%d"%(size[0],i))
            r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll","wait 0.1")
        show(size,pg,len(n),out)
o.shut(r); show("s",round(time.time()-t0))
