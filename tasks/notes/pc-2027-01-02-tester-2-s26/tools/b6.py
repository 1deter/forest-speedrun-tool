# the crane: RESTART and Go while on it; then its own exit first, RESTART or Quick load in the next line; used again
clock.make_state(r,"e2e-s26-cr",(650.0,LAND[1],-700.0),hands=True,start="manual"); e2e.segments(r.context(),F.spot("e2e-s26-go",660.0,LAND[1]+.1,-690.0)); g.run("wait 0.5")
def one(t,*l):
    onit(); T_(); q=g.run("get %s CraneTrigger._state"%c)[0]; mk=r.mark(); z=g.run(*l,timeout=300,errors_ok=True); show(t,"| was"," ".join(q.lines)[-16:],[v.error for v in z if v.error]); cs("  after"); show("  ",errs(mk)[:3],says(mk)[:3])
OUT="call %s SpecialActions.SendMessage ForceCraneReset"%LP
one("RESTART","restart e2e-s26-cr","wait 1"); g.run(OUT,"wait 0.5",errors_ok=True); cs("  its exit called now")
one("Go","go e2e-s26-go","wait 1"); g.run(OUT,"wait 0.5",errors_ok=True)
one("exit, then RESTART",OUT,"restart e2e-s26-cr","wait 1"); walk()
one("exit, then Quick load",OUT,"restore e2e-s26-crane","wait 1"); walk()
one("exit, then Go",OUT,"go e2e-s26-go","wait 1"); walk()
onit(); T_(); cs("used again"); T_(); cs("let go by Take")
