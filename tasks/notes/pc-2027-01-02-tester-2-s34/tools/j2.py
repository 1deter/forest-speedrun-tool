# the clean start: an ordinary spot, RESTART and Quick load, he walks after each; then every warning and error line since the game began
b.clean(r); MK5=r.mark(); A5="e2e-s34-plain%s"%time.strftime("%M%S"); xx,yy,zz=LAND
x.clock(r).make_state(r,A5,LAND,narrow=True,hands=True)
g.run("tp %.1f %.1f %.1f 90"%(xx+12,yy,zz+5),"wait 1"); show("away",me())
g.run("restart "+A5,"wait 2.5",timeout=200); show("RESTART at",me()); r.shot("j-restart"); walk("walks")
g.run("tp %.1f %.1f %.1f 90"%(xx+12,yy,zz+5),"wait 1"); g.run("restore "+A5,"wait 2.5",errors_ok=True,timeout=200); show("Quick load at",me()); r.shot("j-quick"); walk("walks")
show([l[21:200] for l in r.said(MK5).splitlines() if "in place: done" in l or "Full load" in l],errs(MK5))
grid("j2",["j-restart","j-quick"],box=(0,0,1,1),w=700,cols=2)
import glob; lg=[q for q in glob.glob("C:/ForestCopies/2/BepInEx/LogOutput*.log")]; L_=open(lg[0],encoding="utf-8",errors="replace").read().splitlines(); show(lg,len(L_)); E_=[l[:200] for l in L_ if re.match(r"\[(Error|Fatal|Warning)",l) or "Exception" in l]; show(len(E_)); [show(l) for l in dict.fromkeys(E_)]
