show([l[:110] for l in g.run("members lb_Bird",errors_ok=True)[0].lines][:70])
show([l[:110] for l in g.run("members gooseController",errors_ok=True)[0].lines][:50])
show([l[:110] for l in g.run("type gooseController all max=6","find ForestOverlay_Actor_animal",errors_ok=True)[0].lines])
