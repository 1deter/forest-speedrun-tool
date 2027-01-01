# one of the ceiling family brought to the floor asleep, the other awake, then the capture (06.py of the last play)
fe=lambda: {l.split()[1].split("/")[0]:l.split()[0] for l in g.run("type mutantFollowerFunctions 90 max=8")[0].lines if re.match(r"\s*#",l)}
es=enemies(90); upset(); rt=fe(); ce=[e for e in es if e[2][1]>5]; fl0=[e for e in es if e[2][1]<=5][0]; R1=rt[fl0[1]]; R2=rt[ce[0][1]]
g.run(*["call %s mutantFollowerFunctions.switchToSleep"%h for h in (R1,R2)],"wait 12",errors_ok=True); show("slept",full(enemies(60)))
b_=[e for e in enemies(90) if e[1]==ce[0][1]][0]
if b_[2][1]>5: g.run("set %s Transform.position -552.2,-4.5,846.6"%R2,"set %s Transform.eulerAngles 0,109,0"%b_[0],"wait 1",errors_ok=True)
a_=[e for e in enemies(90) if e[1]==ce[1][1]][0]; g.run("call %s PlayMakerFSM[2].SendEvent toNoise"%a_[0],"wait 2",errors_ok=True); show("before",full(enemies(60)))
def prep(r): return ["tp -553 -2.6 844 200"]
C5.make_state(r,SV,CV,prepare=prep,narrow=True); show("after",full(enemies(60))); show("file",filed(SV,60,CV)); pic("cave-captured")

world("captured")
