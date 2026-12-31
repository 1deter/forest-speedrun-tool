A=s.known(r,"e2e-tao-sap")["at"]; W=A["walked"]["t"]; m=r.mark(); s.show(r,"e2e-tao-sap"); s.view(r,"ThirdPerson")
def turn(tag):
    a=st(); one=[UT+"timeScale",UT+"time","call %s._orbit.Turn 6 0"%RU,"wait 0.03"]; q=g.run(*(one*30),timeout=60); sc=[s.value(z) for z in q if z.cmd.endswith("timeScale")]
    show(tag,"orbit",vals("get %s._orbit.Distance"%RU,"get %s._orbit.Yaw"%RU),"timeScale seen while turning",sorted(set(sc)),"| after:",world(2.0,0.05)); c=st(); show("   time before/after",a["time"],c["time"],"scale",c["scale"])
g.run(*jump(W),"wait 3"); r.shot("5-tp0"); turn("paused by the sapling, half round"); r.shot("5-tp1"); turn("and round again")
g.run(*jump(9999),"wait 4"); show("end",st()); turn("at the end")
s.view(r,"FirstPerson"); g.run(*jump(0.5),"wait 3")
for t in (1,1,1,1,1):
    a=st(); g.run("call %s.BarStep 1"%RU); r.shot("5-s%d-a"%int(float(a["T"])*10)); q=world(1.6,0.05); r.shot("5-s%d-b"%int(float(a["T"])*10)); n="5-s%d-"%int(float(a["T"])*10); c=st(); show("step +1 s from",a["T"],"to",c["T"],q,"| whole",round(float(c["time"])-float(a["time"]),2),"| picture just after vs 2 s on",diff(n+"a",n+"b"))
a=st(); q=g.run(*(["call %s.BarStep -1"%RU,"wait 0.2"]*5)); w=world(2.5,0.05); c=st(); show("5 quick steps back",w,"whole",round(float(c["time"])-float(a["time"]),2))
a=st(); g.run("call %s.BarStep 5"%RU); w=world(3,0.05); c=st(); show("step +5 s",a["T"],c["T"],w,"whole",round(float(c["time"])-float(a["time"]),2))
r.shot("5-still1"); time.sleep(2); r.shot("5-still2"); show("standing still, 2 s apart",diff("5-still1","5-still2")); show(errs(m)); x.leave(r)
