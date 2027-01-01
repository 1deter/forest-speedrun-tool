o4=r.shared("41_game_options"); t0=time.time(); mk=r.mark(); x.leave(r)
def sl(tag): return [[round(v) for v in b_] for b_ in o4.tracks(m.take(r,tag,o4.ROWS[PG]))]
for PG in ("display","gameplay","controls"):
    o4.open_options(r,PG); g.run("wait 0.5"); q=sl("o2"+PG); show(PG,q)
    r.real("move",0.1,900,1000) if 0 else None
    pic("o2-"+PG)
PG="controls"; q=sl("o2c"); a=q[0]; W=int(a[0]+a[2]/2); show("aim",a)
show(errs(mk),round(time.time()-t0))
