# step 1, 6: RESTART of a spot without a pot, the own pot on the fire
show("film",sorted(spot()["at"])); litfire() if not BB.of(r,"Fire2",*FA) else None
show("before",lying(),"pots",put_pot(),clock_()); ingredient(); g.run("wait 1"); ingredient(True); pic("s1-pot-on"); show("on",lying(),clock_())
mk=again_(SPOT); show("at once",lying(),pots())
for k in (0.5,1,2,5): g.run("wait %g"%k); show("+%g"%k,lying(),"own",len(pots()))
show(said_(mk)); view_(); pic("s1-after"); show([re.sub(r"\s+"," ",l.strip())[:100] for l in g.run("type PickUp 8 all max=40",errors_ok=True)[0].lines][:12])
