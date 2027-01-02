ld=lambda m_: [l.split("] ",1)[-1][:150] for l in r.said(m_).splitlines() if re.search(r"skipped a cave|Load timing: Unload|restored in|Restore.*done|asset clean-up",l)]
mk=r.mark()
if w14.in_cave(r): g.run("axis Vertical -1 1.5","wait 1.7","press Take","wait 5"); show("first out",not w14.in_cave(r))
w14.walk_in(r); w14.through(r,True); g.run("axis Vertical -1 1.2","wait 1.3","press Take","wait 0.4"); show("exit walk began",w14.walking(r)); w14.through(r,False) if w14.walking(r) else None; show("out",not w14.in_cave(r),w14.here(r)); g.run("wait 3"); pic("t4-out"); show(ld(mk),errs(mk),priv())
