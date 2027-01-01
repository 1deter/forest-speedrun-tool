t0=time.time(); n=w17.NAMES[w17.LONG]
if not e2e.in_game(r.g): e2e.load_slot(r.context(), e2e.SLOT)
mk=r.mark(); show("listed already",w17.web(r,"WebSpots.Count"),w17.web(r,"WebBusy")); onpage("start"); show(repr(p.field(r,"_filter")))
show("says",L.do(r,"spot "+n,1,2)); K("3c",1.2); pic("j1"); onpage("first thing"); show("count",w17.web(r,"WebSpots.Count"),"row",find("j1x",n[:20],part=True,last=False)); g.run("wait 2"); pic("j2"); show("row",find("j2x",n[:20],part=True,last=False),errs(mk),round(time.time()-t0))
