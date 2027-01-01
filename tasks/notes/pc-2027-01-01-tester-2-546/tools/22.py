import re
M=r.shared("38_hit_broken"); BB=M.built(r); W=M.A
q=g.run("find LogHolder 30 max=8",errors_ok=True)[0]; show([l.strip()[:150] for l in q.lines],q.error); show("player",g.get("player","Transform.position"),"plot",W)
for l in q.lines[1:4]:
    h=re.match(r"\s*(#-?\d+)",l)
    if h: show([a.strip()[:140] for a in g.run("inspect "+h.group(1),errors_ok=True)[0].lines][:25])
