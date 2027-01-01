# a spot with a start state and a checkpoint on the surface; 30 m apart; its state captured by passing it
SID="e2e-t2855"; PX=(620,94.95,-693); CX=(605,0,-693); r.shared("05_clock_start").make_state(r,SID,PX,start="manual",narrow=True)
g.run("tp %d 95.5 %d 270"%(CX[0],CX[2]),"wait 2"); show("cp place",feet()); q=g.run("select "+SID,"addcp","wait 1",errors_ok=True); show([a.error or a.lines for a in q])
m=r.mark(); q=g.run("restart "+SID,"wait 2",timeout=120,errors_ok=True); show(q[0].error,feet()); c=vals("get player Transform.position")
g.run("axis Vertical 1 5","wait 5.5","release all",timeout=60); show("walked to",feet()); g.run("wait 2")
show([l.split("] ",1)[-1][:200] for l in r.said(m).splitlines() if "heckpoint" in l]); r.shot("6-checkpoint")
