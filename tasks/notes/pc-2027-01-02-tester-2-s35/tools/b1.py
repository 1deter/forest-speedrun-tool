# the clean start: an ordinary spot, RESTART, a savestate there, Quick load; he walks after each; the log's errors since the start
b.clean(r); MK5=r.mark(); t_=time.strftime("%M%S"); A5="e2e-s35-plain"+t_; Q="e2e-s35-quick"+t_; xx,yy,zz=LAND
x.clock(r).make_state(r,A5,LAND,narrow=True,hands=True)
away=lambda: g.run("tp %.1f %.1f %.1f 90"%(xx+12,yy,zz+5),"wait 1")
away(); show("away",me()); g.run("restart "+A5,"wait 2.5",timeout=200); show("RESTART at",me()); r.shot("j-restart"); walk("walks")
g.run("tp %.1f %.1f %.1f 90"%(xx,yy,zz),"wait 1"); show(ln("capture "+Q,"wait 1.5",t=120)); away(); show(ln("restore "+Q,"wait 2.5",t=200)); show("Quick load at",me()); r.shot("j-quick"); walk("walks")
show([l[21:170] for l in r.said(MK5).splitlines() if "in place: done" in l or "Full load" in l],errs(MK5))
for n_ in ("j-restart","j-quick"): cr(n_,n_,(0,0,1920,1080),640)
import glob; L_=open("C:/ForestCopies/2/BepInEx/LogOutput.log",encoding="utf-8",errors="replace").read().splitlines(); E_=[l[:200] for l in L_ if re.match(r"\[(Error|Fatal|Warning)",l) or "Exception" in l]; show(len(L_),len(E_)); [show(l) for l in dict.fromkeys(E_)]
