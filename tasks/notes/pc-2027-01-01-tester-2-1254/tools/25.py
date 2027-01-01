t0=time.time(); BB.clean(r); g.run("tp %.1f %.1f %.1f 270"%(q[0]+40,q[1]+8,q[2]+40),"wait 2")
S.show(r,BSID); S.view(r,"FirstPerson"); s0=t1-5.5
g.run("set %s._clock.T %.3f"%(RC,s0),"set %s._camSnap true"%RC,"wait 1.5"); show("before the bush",bend()); r.shot("f-before")
n=int((t1-s0)*30)
for k in range(0,n,30): g.run(*[c for i in range(k,min(k+30,n)) for c in ("set %s._clock.T %.4f"%(RC,s0+(i+1)/30.0),"wait 0.03")],timeout=60)
show("stepped to",clock(),bend()); r.shot("f-stepped"); tog(); g.run("wait 0.5"); r.shot("f-05"); g.run("wait 2"); S.hold(r); show("played",clock(),bend()); r.shot("f-25"); mk=r.mark(); r.shared("replays").leave(r); show(errs(mk),"s",round(time.time()-t0))
g.run("set static:Cheats NoEnemies true","tp -435.4 127 1444.7 0","wait 4"); show("caps",S.nearest(r,"PickUp",60,"ushroom")[:5]); show("pots",S.nearest(r,"PickUp",60,"pot")[:3])
