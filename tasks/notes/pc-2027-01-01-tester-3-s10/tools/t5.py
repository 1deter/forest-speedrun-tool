# the LOCAL pages of the downloaded copy, and the own spot's EDIT
p.show(r,w17.LONG); words("g1"); r.shot("g1"); p.turn(r,w17.LONG,p.EDIT); words("g2"); r.shot("g2"); g.run("tab close","wait 0.4")
n=w17.NAMES[w17.LONG]
for k_ in ("f9","f11","f4","f1","f3"):
    a_=L.do(r,"bind %s removespot %s"%(k_,n)); show(k_,a_)
    if not a_.startswith("not run"): break
