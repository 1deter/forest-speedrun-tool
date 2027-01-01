t0=time.time()
def caps():
    o={}
    for l in g.run("type PickUp 90 max=300",errors_ok=True)[0].lines:
        a=S.PLACE.search(l)
        if a and re.search(r"shroom|cap|chant|aman|puff|jack",l,re.I) : o[tuple(round(float(v),1) for v in a.groups())]=re.sub(r"\s+"," ",l)[:110]
    return o
al={}
for dx in (-90,-60,-30,0,30,60,90):
    for dz in (-60,-20,20,60):
        g.run("tp %d %d %d 0"%(-435+dx,135,1444+dz),"wait 0.9",errors_ok=True,timeout=60); al.update(caps())
    if time.time()-t0>60: break
show(len(al)); [show(k,v) for k,v in al.items()]
