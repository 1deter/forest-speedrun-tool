B=r.shared("buildings"); k=r.mark(); x,z=560,-640
show([B.said(a)[-100:] for a in g.run(B.probe("Stand",x,z-4,0),"wait 1",B.probe("Make","Floor"),"wait 0.5",B.probe("Aim",x,z,24),"wait 0.2",B.probe("Place"),"wait 2.5",errors_ok=True) if a.cmd.startswith("call")]); g.run(B.probe("Stand",x,z-30,0),"wait 2"); pic("7-bigfloor"); show([l.split("] ",1)[-1][:190] for l in r.said(k).splitlines() if "Replay: " in l],errs(k))
# the cave, then a stick
d=r.shared("14_cave_doors"); k=r.mark(); g.run("release all","tab close","set player Transform.position 598.94,69.11,940.89","wait 4"); b("player"); pic("7-door")
