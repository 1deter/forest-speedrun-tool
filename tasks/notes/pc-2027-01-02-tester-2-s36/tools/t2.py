# T-2895 step 2, first half: a fresh one as a savestate, Quick load twice; then the ordinary place (the job's point 2)
P0=setup("x"); read("2 placed"); Q2="e2e-s36-quick%s"%time.strftime("%M%S"); show(ln("capture "+Q2,"wait 1.5",t=120)[0][:90])
for i in (1,2): rs(Q2,"restore"); read("2 Quick load %d"%i)
b.clean(r); xx,yy,zz=LAND; A5="e2e-s36-plain%s"%time.strftime("%M%S"); x.clock(r).make_state(r,A5,LAND,narrow=True,hands=True)
far=lambda: g.run("tp %.1f %.1f %.1f 90"%(xx+12,yy,zz+5),"wait 1"); far(); show("away",me()); rs(A5); show("RESTART at",me()); r.shot("j-restart"); walk("walks")
Q5="e2e-s36-plainq%s"%time.strftime("%M%S"); g.run("tp %.1f %.1f %.1f 90"%(xx,yy,zz),"wait 1"); show(ln("capture "+Q5,"wait 1.5",t=120)[0][:90]); far(); show("away",me()); rs(Q5,"restore"); show("Quick load at",me()); r.shot("j-quick"); walk("walks")
grid("j",["j-restart","j-quick"],box=(0,0,1,1),w=640,cols=2)
import glob; lg=glob.glob("C:/ForestCopies/2/BepInEx/LogOutput*.log"); L_=open(lg[0],encoding="utf-8",errors="replace").read().splitlines(); E_=[l[:200] for l in L_ if re.match(r"\[(Error|Fatal|Warning)",l) or "Exception" in l]; show(lg,len(L_),len(E_)); [show(l) for l in list(dict.fromkeys(E_))[:12]]
