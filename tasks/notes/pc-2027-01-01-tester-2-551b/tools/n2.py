t0=time.time(); sid="e2e-t2285-b"; S.known(r,sid); mk=S.show(r,sid); view()
g.run(*S.stand(r,11.0)); hh=hs(); g.run(*S.stand(r,9.5)); g.run("call %s._clock.TogglePause"%RC); rows=poll(CK,13,0.35,hh); S.hold(r); show("N1 played"); show(*["\n  %s %s"%(a," ".join(w for w in v.split() if not w.endswith(":0/0F"))) for a,v in rows])
show("log",sorted(set(re.sub(r".*?(copy made|is not shown|part\(s\) in)",r"\1",l)[:170] for l in r.said(mk).splitlines() if re.search(r"copy made|is not shown|part\(s\) in the run",l) and "Bridge #" not in l))[:8],"errs",errs(mk)[:4],round(time.time()-t0))
