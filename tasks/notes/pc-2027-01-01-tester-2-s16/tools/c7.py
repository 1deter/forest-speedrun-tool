t0=time.time(); mk=r.mark()
for p_ in ((-746,-12,774),(-344,-24,668),(-206,21,352)):
    g.run("tp %g %g %g"%p_,"wait 8",errors_ok=True,timeout=60); show("at",p_,"bodies within 90 m",[(n[-10:],[round(c) for c in q]) for h,n,q in enemies(90)],caves()); pic("c7-%d"%-p_[0])
show(gerr(mk),round(time.time()-t0))
