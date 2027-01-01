ld=lambda m_: [l.split("] ",1)[-1][:170] for l in r.said(m_).splitlines() if re.search(r"skipped a cave|Load timing: Unload|[Rr]estored|asset clean-up",l)]
q=g.run("capture t21-out","wait 1",errors_ok=True)[0]; show(q.error or q.lines[-1:]); w14.walk_in(r); w14.through(r,True); g.run("wait 2"); q=g.run("capture t21-cave","wait 1",errors_ok=True)[0]; show(q.error or q.lines[-1:])
for n in ("t21-out","t21-cave","t21-out"):
    mk=r.mark(); q=g.run("restore "+n,"wait 4",errors_ok=True,timeout=60)[0]; show(n,q.error or q.lines[-1:],"in cave",w14.in_cave(r),[round(v) for v in w14.here(r)],ld(mk)[:5],errs(mk),priv()); r.shot("t5-%s-%d"%(n,len(r.said(mk))%97)); 
