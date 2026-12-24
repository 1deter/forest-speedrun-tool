"""n4.py: a door pushed open and left: its angle over 6 s without a replay, then before / after WATCH + ESC"""
from ra import *
j=json.load(open("../out/n1.json")); f=j["f"].replace("\\","/"); H=[h for h,p in doors() if not p.startswith("631.1")][0]
A="get %s WallDoor._targetRb.rotation.eulerAngles.y"%H; V="get %s WallDoor._targetRb.angularVelocity.y"%H
def rd(l,n,gap): 
    o=val(q(sum([["wait %.2f"%gap,A] for _ in range(n)],[])+[V])); print(l,re.findall(r"= (-?[\d.]+)",o),flush=True)
PUSH=["tp 648.4 95.2 -685.6 270 5","wait .4","axis Vertical 1 .7","wait 1","tp 650 95.3 -693 0 0"]
q(PUSH); rd("pushed, no replay",6,1.0)
q(PUSH); rd("pushed again",2,.5)
print(ask("~Rep Watch %s %s"%(f,j["spot"]))[:40]); q(["wait 1","~Rep At 56.06 FirstPerson 1","wait .5"]); rd("in WATCH",2,.3)
q(["~Rep Stop"]); rd("after ESC",6,.2)
