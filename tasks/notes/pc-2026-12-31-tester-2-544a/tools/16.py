go("case"); m=w1(); g.run(*s.stand(r,rr()["open"]["t"]+1)); g.run("wait 1.5"); cz("16-at-A","b"); n=0
for i in range(3):
    g.run(*jump(rr()["end"]["t"]+1.0),"wait 0.4",*jump(rr()["open"]["t"]+1.0),"wait 0.4"); r.shot("16-j%d-early"%i); g.run("wait 1.2"); cz("16-j%d"%i,"b")
end(); g.run("wait 1"); show("on",x.on(r)); cz("16-own-zone-after","case",False)
go("b"); cz("16-b-before","b",False); w1(); g.run(*s.stand(r,rr()["open"]["t"]+1)); g.run("wait 1"); end(); g.run("wait 1"); cz("16-b-after","b"); show(fails(m)[-3:],errs(m))
