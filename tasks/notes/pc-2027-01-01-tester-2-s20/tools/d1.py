mk=r.mark(); H=r.site.server.RequestHandlerClass; r.site.spots.update(w17.SPOTS); H.online=dict(w17.ONLINE); w17.ready(r)
p.show(r,w17.MINE,p.TIMES); r.window(1024,768); g.run("wait 0.8"); r.shot("d1t"); r.window(*m.BIG); show(errs(mk)); i=Image.open(r.folder/"d1t.png").convert("RGB"); i.save(str(r.folder/"d1t.jpg"),quality=85)
