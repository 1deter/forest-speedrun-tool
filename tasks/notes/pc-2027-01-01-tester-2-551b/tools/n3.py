t0=time.time(); view(); mk=r.mark()
def J(*ts):
    show("from before, then",ts); g.run(*S.stand(r,9.0))
    for t in ts: g.run(*S.stand(r,t)); one("at")
J(12.0,16.5,12.0); J(15.0,18.5,12.5,18.5); J(13.4,18.9,13.4); show("errs",errs(mk)[:4],round(time.time()-t0))
