i=[k for k,a in zip(range(20,320),g.run(*["call %s.Ctx.Inventory.NameForId %d"%(RU,k) for k in range(20,320)],errors_ok=True)) if a.lines and "tennis" in a.lines[0].lower()]
g.run(*s.STASH); g.run(s.add(i[0]),s.equip(i[0]),"wait 2"); 
def bi(): return [(l.split()[0],vals("get %s BurnableItem._state"%l.split()[0],"get %s BurnableItem._fuel"%l.split()[0])) for l in g.run("type BurnableItem 6 all max=4")[0].lines if l.strip().startswith("#")]
for _ in range(4):
    g.run("hold Lighter 1.2","wait 3"); show(bi())
    if "Burning" in str(bi()): break
cave(); h=bi(); show(h)
if h: g.run("set %s BurnableItem._fuel 900"%h[0][0],errors_ok=True)
r.shot("31-ball"); show("loose",loose()); m=wc(); look("31-ball"); flyto("31-ball-fly",-184.3,55.4,1011.4); show("diff",diff("31-ball-player","19-empty-player"),diff("31-ball-free","19-empty-free")); end(); r.shot("31-ball-esc"); show(bi(),lum("31-ball"),lum("31-ball-esc"),errs(m))
