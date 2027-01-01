R27=r.shared("27_body_hands"); R27.wrapped(r); cave(); r.shot("20-before"); show(burns(),lum("20-before"))
q=g.run("type BurnableCloth 5 max=10",errors_ok=True)[0]; show(*[l.strip()[:150]+"\n" for l in q.lines])
h=re.search(r"(#-?\d+)"," ".join(q.lines)); 
if h: show(*[l.strip()[:110]+"\n" for l in g.run("fields %s BurnableCloth"%h.group(1),errors_ok=True)[0].lines][:45])
