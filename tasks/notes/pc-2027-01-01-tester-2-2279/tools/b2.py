SID="e2e-t2279-sleep"; AT=(545.0,55.0,-13.0)
def prep(r):
    g.run("tp 545 56 -13 270","wait 1.5",*S.tilt(14),"wait 1"); show("before",quick(enemies(60))); pic("s-before"); return ["tp 545 55 -13 270"]
C5.make_state(r,SID,AT,prepare=prep,narrow=True)
def pk(): return [(h,fsm(h,"action_sleepingFSM")) for h,n,p in enemies(60)]
PK=pk(); show(PK); go(SID,"n1 first after the slot",poke=PK,picw=True,picr=True)
