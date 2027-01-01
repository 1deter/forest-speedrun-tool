t0=time.time()
x=r.shared("replays"); x.calm(r)
for p in ((828,98,-707),(625,60,-702),(448,75,109),(700,90,-500),(300,80,200),(500,80,300),(100,80,500),(-300,80,300),(600,80,0),(900,90,-300),(-100,60,-200),(200,70,800)):
    g.run("tp %d %d %d 0"%p,"wait 3",errors_ok=True,timeout=60)
    f=S.nearest(r,"PickUp",70,"ushroom"); show(p,"mushrooms",len(f),[tuple(round(v,1) for v in a) for _,a in f][:5]," pots",len(S.nearest(r,"PickUp",70,"pot")),"sticks",len(S.nearest(r,"PickUp",70,"stick")))
    if time.time()-t0>70: break
