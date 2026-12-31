P=s.known(r,"e2e-tao-p")["at"]; Q=s.known(r,"e2e-tao-q")["at"]; m=r.mark()
g.run("tp 775 140 -607 270","wait 4"); show("watcher",d.here(r),zz())
s.show(r,"e2e-tao-p"); s.view(r,"FirstPerson"); g.run(*jump(P["shut"]["t"]),"wait 2.5"); show("first run, shut",zone(keep()["c"])); r.shot("19-p-shut"); g.run(*jump(P["open"]["t"]),"wait 2"); r.shot("19-p-open"); show(st())
s.x if 0 else None
x.ask(r,"e2e-tao-q"); r.until("the second",lambda: vals("get %s._camOn"%RU)[0]=="True",20); g.run("wait 0.5"); s.hold(r); show("on now",vals("get %s._clock.Length"%RU),"of the two:",P["end"]["t"],Q["end"]["t"])
g.run(*jump(Q["there"]["t"]),"wait 2"); r.shot("19-q-2s"); show("second, 2 s",zone(keep()["c"])); g.run("wait 2"); r.shot("19-q-5s"); show("5 s",zone(keep()["c"]),st())
for a in inst(keep()["c"])[1][:4]: show("  ",a[:2],parts(a[0].split()[0])[0])
show(errs(m))
