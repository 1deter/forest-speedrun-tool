names={i:g.run("call %s.Ctx.Inventory.NameForId %d"%(RU,i),errors_ok=True)[0].lines for i in ()}
q=[(i,a.lines[0]) for i,a in zip(range(20,320),g.run(*["call %s.Ctx.Inventory.NameForId %d"%(RU,i) for i in range(20,170)],errors_ok=True)+g.run(*["call %s.Ctx.Inventory.NameForId %d"%(RU,i) for i in range(170,320)],errors_ok=True)) if a.lines and re.search("bomb|molotov|spear|torch|stick|cloth",a.lines[0],re.I)]; show(q)
R27=r.shared("27_body_hands"); m=r.mark(); 
try: R27.wrapped(r); show("lit again",burns())
except Exception as e: show("not lit:",str(e)[:200])
r.shot("24-again"); show(burns(),d.here(r))
if burns()=="True": cave(); fuel(900); wc(); look("24-axe"); show("diff",diff("24-axe-player","19-empty-player"),diff("24-axe-free","19-empty-free")); end(); g.run("wait 1"); r.shot("24-esc"); show(lum("24-esc"),errs(m))
