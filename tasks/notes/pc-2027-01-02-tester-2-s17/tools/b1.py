mk=r.mark(); step("30_plants_trees","2"); show([l[-700:] for l in r.said(mk).splitlines() if "Replay world: the run changed" in l or "Pickups" in l][:6])
