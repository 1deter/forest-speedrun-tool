mk9=r.mark(); z=time.time(); g.run(S.equip(80),"wait 2",errors_ok=True); r.shot("v11-axe"); [g.run("press Fire1","wait 2.5",errors_ok=True) for _ in range(3)]; r.shot("v10-up"); ta=T_()
for i in range(4):
    g.run(KILL,"wait 1",errors_ok=True); d_=[S.value(q) if not q.error else q.error for q in g.run("get player PlayerStats.Dead","get player PlayerStats.DeadTimes","get player PlayerStats.Health",errors_ok=True)]; show("hit",d_)
    if d_[0]=="True": break
    g.run("press Fire1","wait 3",errors_ok=True)
if d_[0]=="True":
    try: r.until("the next attempt",lambda: C.attempt(r)>n1 and C.is_open(r) and e2e.in_game(g) and not C.covered(r),60)
    except Exception as e: show(e)
show("attempt",C.attempt(r),"open",C.is_open(r),"running",C.running(r),"died about",ta,round(time.time()-z)); r.shot("v10-next")
show([l.split("] ",1)[-1][:170] for l in r.said(mk9).splitlines() if re.search(r"(Load timing: (hitch|scene 'For|game timer)|Run mode: |Death)",l)][:24],errs(mk9)[:3])
