x=r.shared("replays"); out=S.known(r,"e2e-2859-bush"); q=out["bush"][0]
l=[l for l in g.run("type touchBendingCollisionGS all max=6000",timeout=60)[0].lines]; o=[]
for z in l:
    h=re.match(r"\s*(#-?\d+)\s+(\S+)",z); a=S.PLACE.search(z)
    if h and a and e2e.dist(tuple(float(v) for v in a.groups()),q)<5: o.append((h.group(1),h.group(2),a.groups()))
show(len(l),o[:5])
if o: b("fields %s touchBendingCollisionGS"%o[0][0])
b("type touchBendingPlayerListener max=6")
