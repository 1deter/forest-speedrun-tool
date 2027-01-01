B=r.shared("buildings"); k=r.mark(); S_=B.said
def lay(kind,x,z,half,reach,back,name,finish=True):
    o=g.run(B.probe("Stand",x,z-4,0),"wait 0.5",B.probe("Make",kind),"wait 0.5",B.probe("Aim",x,z,half),"wait 0.2",B.probe("Place"),"wait 1.5",errors_ok=True,timeout=120)
    show(kind,[S_(a)[-90:] for a in o if a.cmd.startswith("call")])
    if finish: show([S_(a)[-120:] for a in g.run(B.probe("Build",x if reach>0 else x-half,z,abs(reach)),"wait 2",errors_ok=True,timeout=120)][:1])
    g.run(B.probe("Stand",x,z-back,0),"wait 1.2"); pic("5-"+name)
lay("Shelter",660,-711,2,6,9,"left",False); lay("LeafShelter",636,-711,2,6,9,"leaf"); lay("WallEx",612,-700,9,-5.5,13,"wall"); lay("Floor",636,-670,12,20,22,"floor")
lay("Dock",636,-441,6,9,16,"dock")
show([l.split("] ",1)[-1][:200] for l in r.said(k).splitlines() if "Replay" in l]); show(errs(k))
