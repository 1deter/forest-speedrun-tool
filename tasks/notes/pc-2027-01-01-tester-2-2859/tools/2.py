AT=(525.0,53.3,-5.0); C5=r.shared("05_clock_start")
def prep(r):
    g.run("tp 525 54 -5 270","wait 2",*S.tilt(8),"wait 1.5"); rd("before the capture"); pic("s1-before"); return ["tp 525 53.5 -5 270"]
mk=r.mark(); C5.make_state(r,SID,AT,prepare=prep,narrow=True)
show([l[:300] for l in r.said(mk).splitlines() if "sleep" in l.lower()][-3:])
if len([1 for h,n,p in enemies(60) if "sleeping" in read(h)["fsm"]])<2: raise e2e.Fail("nobody asleep")
restart("first",pics=True)
