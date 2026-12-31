A=s.known(r,"e2e-tao-sap")["at"]; W=A["walked"]["t"]; m=r.mark(); s.show(r,"e2e-tao-sap"); s.view(r,"ThirdPerson")
def turn(tag):
    a=st(); one=[UT+"timeScale","call %s._orbit.Turn 6 0"%RU,"wait 0.03"]; q=g.run(*(one*30),timeout=60); sc=[s.value(z) for z in q if z.cmd.endswith("timeScale")]
    w=world(1.5,0.05); c=st(); show(tag,"distance, yaw",vals("get %s._orbit.Distance"%RU,"get %s._orbit.Yaw"%RU),"timeScale while turning",sorted(set(sc)),"after:",w,"whole",round(float(c["time"])-float(a["time"]),2),"scale",c["scale"])
g.run(*jump(W),"wait 2","set %s._orbit.Distance 7"%RU,"wait 1.5"); r.shot("6-t0"); turn("by the sapling"); r.shot("6-t1"); turn("round again")
L=[v for v in vals("get %s._clock.Length"%RU,"get %s._clock.End"%RU,"get %s._clock.Duration"%RU) if "ERR" not in str(v)]; show("length",L)
g.run(*jump(A["end"]["t"]-0.6),"wait 3",TOG,"wait 6"); show("ran to its end",st()); 
g.run("wait 2.5"); r.shot("6-e0"); turn("at the end"); r.shot("6-e1"); show(errs(m)); x.leave(r)
