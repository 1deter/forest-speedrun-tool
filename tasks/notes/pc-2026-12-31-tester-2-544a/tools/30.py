q=[(i,a.lines[0][-24:]) for i,a in zip(range(20,320),g.run(*["call %s.Ctx.Inventory.NameForId %d"%(RU,i) for i in range(20,320)],errors_ok=True)) if a.lines and re.search("tennis",a.lines[0],re.I)]; show(q)
g.run(*s.STASH); g.run(s.add(57),s.equip(57),"wait 2"); cs=[l for l in g.run("type BurnableCloth 5 all max=10")[0].lines if "stickHeld/" in l]; show(cs)
if cs:
    c=cs[0].split()[0]; show(g.run("call %s BurnableCloth.EnableBurnableCloth"%c,errors_ok=True)[0].error); g.run("wait 1")
    for _ in range(4):
        g.run("hold Lighter 1.2","wait 3")
        if burns()=="True": break
    cave(); show("stick burning",burns(),loose()); r.shot("30-stick"); m=wc(); look("30-stick"); flyto("30-stick-fly",-184.3,55.4,1011.4); show("diff",diff("30-stick-player","19-empty-player"),diff("30-stick-free","19-empty-free")); end(); r.shot("30-stick-esc"); show(burns(),lum("30-stick"),lum("30-stick-esc"),errs(m))
