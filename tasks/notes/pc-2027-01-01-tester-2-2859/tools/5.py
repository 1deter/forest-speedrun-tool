SID="e2e-t1254-clean"; AT=(545.0,55.0,-13.0); C5=r.shared("05_clock_start")
def prep(r):
    g.run("tp 545 56 -13 270","wait 2",*S.tilt(14),"wait 2"); show([(n[7:],v["fsm"][:9],v["base"][:14],v["rand"]) for n,v in ((n,read(h)) for h,n,p in enemies(60))]); pic("c-before"); return ["tp 545 55 -13 270"]
C5.make_state(r,SID,AT,prepare=prep,narrow=True)
restart("c1",pics=True,sid=SID)
