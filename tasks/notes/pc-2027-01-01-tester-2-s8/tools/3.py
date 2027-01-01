x=r.shared("replays"); x.calm(r); t0=time.time()
W=re.compile(r"cap|chant|aman|amin|puff|jack|deer|shroom|fung|pot\b|Pot",re.I)
for p in ((-435,126,1444),(-435,126,1380),(-380,126,1444),(-500,126,1444),(-435,126,1510),(-300,120,1400),(-550,126,1350),(-700,120,1300),(277,70,1108)):
    g.run("tp %d %d %d 0"%p,"wait 3.5",errors_ok=True,timeout=60)
    o=[]
    for l in g.run("type PickUp 70 max=200",errors_ok=True)[0].lines:
        a=S.PLACE.search(l)
        if a and W.search(l): o.append(re.sub(r"\s+"," ",l)[:95])
    show(p,len(o),"\n   ".join(o[:5]))
    if time.time()-t0>70: break
