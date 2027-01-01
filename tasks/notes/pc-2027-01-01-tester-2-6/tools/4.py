# a hut with a door: what its lock's picture is called, and from where it shows
BB.clean(r); show([q for q in up.__defaults__])
for kind,(x,z) in (("LogCabin",(636.0,-711.0)),("LeafHut",(660.0,-729.0))):
    p_=up(kind,x,z,back=9,half=4); show(kind,p_)
    if not p_: continue
    for d in (7,5,3.5):
        g.run(BB.probe("Stand",p_[0],p_[1]-d,0),"wait 1.2"); r.shot("%s-%s"%(kind,d))
    for t in ("SheenBillboard","TriggerLockDoor","DoorLock"):
        show(t,[l[:150] for l in g.run("type %s 12 max=12"%t,errors_ok=True)[0].lines][:12])
