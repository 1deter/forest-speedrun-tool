SID="e2e-1179-camp2"; t0=time.time(); g.run("tp 1154.5 96 -689 270","wait 2"); at=c10.here(r); at=(at[0],at[1]-0.5,at[2]); show("he stands",at)
def prep(r): g.run("tp %.2f %.2f %.2f 270"%at,*S.tilt(8),"wait 1.5"); rd("at the capture",40); pic("t2-cap"); return ["tp %.2f %.2f %.2f 270"%at]
c5.make_state(r,SID,at,prepare=prep); show(round(time.time()-t0))
