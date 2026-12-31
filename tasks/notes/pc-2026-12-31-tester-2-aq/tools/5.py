show("he stands",d.here(r)); q=g.run("restore e2e-tap-q1","wait 3",timeout=120)[0]; rd("a load"); show("he stands",d.here(r))
pl=d.here(r); show("from the red one's spot %.1f m"%math.hypot(pl[0]-974.71,pl[2]+593.73))
q=g.run("type Collider 9 max=60",errors_ok=True)[0]
for l in q.lines:
    a=s.PLACE.search(l)
    if a and math.hypot(float(a.group(1))-974.71,float(a.group(3))+593.73)<4: show("  ",re.sub(r"\s+"," ",l.strip())[:150])
