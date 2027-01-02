at1=C.mode(r,"_attemptId"); n1=C.attempt(r); mk8=r.mark(); KILL="call player PlayerStats.Hit 500 true Physical"; sp=[]
t1=T_(); g.run(KILL,"wait 1"); r.until("awake after the first death",lambda: not C.covered(r) and e2e.in_game(g) and g.get("player","PlayerStats.Dead")=="False",60); g.run("wait 12",timeout=30); show("first death at",t1,"now",T_(),"attempt",C.attempt(r),"running",C.running(r),"in cave",g.get(LP,"IsInCaves")); r.shot("v8-first"); sp.append(g.run("call %s Spikes"%FT)[0].lines[-1][:600]); show(sp[-1])
t2=T_(); g.run(KILL,"wait 0.5"); z=time.time(); show("second at",t2)
try: r.until("the next attempt",lambda: C.attempt(r)>n1 and C.is_open(r) and e2e.in_game(g) and not C.covered(r),55)
except Exception as e: show(e)
show("attempt",C.attempt(r),"open",C.is_open(r),"running",C.running(r),round(time.time()-z)); r.shot("v8-next"); show(g.run("call %s Spikes"%FT)[0].lines[-1][:600])
show([l.split("] ",1)[-1][:170] for l in r.said(mk8).splitlines() if re.search(r"\] (Load timing|Run mode: (attempt|restart))",l)][:24],errs(mk8)[:3])
