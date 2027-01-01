show([l[:200] for l in r.log.since(0).splitlines() if "[Error" in l and "Forest" in l][:6])
ent("unbind y"); show(L.state(r)["said"]); shut()
