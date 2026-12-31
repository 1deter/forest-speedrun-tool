b("tp 749.4 77.2 614.6 270","wait 2"); show(d.here(r)); g.run(*s.tilt(20)); g.run("wait 1"); r.shot("3-both-live")
show("SuitCase comps",s.nearest(r,"SuitCase",25))
q=g.run("type Transform 9 max=3000",errors_ok=True)[0]
for l in q.lines:
    if re.search("SuitCaseSpawnYellow|YellowCrateArrow.Clone.004",l): show(l.strip()[:200])
b("inspect #-120370"); b("inspect #-121538")
