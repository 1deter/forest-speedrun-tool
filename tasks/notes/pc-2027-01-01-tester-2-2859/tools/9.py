C5=r.shared("05_clock_start"); NE="set static:Cheats NoEnemies false"; g.run(NE,errors_ok=True); stop("sleepers, to have the families back",SID_); 
g.run("axis Vertical -1 0.3","wait 5")
def prep(r): g.run(NE,"wait 3",errors_ok=True); show("near 200 m",len(enemies(200)),"all",len(enemies(5000))); return []
if f.holding(g): f.move(g)
g.run("tp 650 95.3 -693 270","wait 6"); C5.make_state(r,"e2e-t1254-none2",(650.0,95.05,-693.0),narrow=True,prepare=prep)
g.run(NE,errors_ok=True)
stop("R3 nobody near","e2e-t1254-none2"); stop("again","e2e-t1254-none2"); stop("with sleepers",SID_); g.run("wait 1","axis Vertical -1 0.3","wait 5"); show([l[-420:] for l in r.said(0 if False else r.mark()).splitlines()][:1])
