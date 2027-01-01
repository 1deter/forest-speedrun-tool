import re
yaw=lambda: float(re.search(r"yaw (-?[\d.]+)"," ".join(g.run("player")[0].lines)).group(1))
def face(want):
    k=0.05
    for _ in range(8):
        a=yaw(); d=(want-a+180)%360-180
        if abs(d)<4: break
        n=max(-1500,min(1500,d/k)); r.real("move",0,20,int(n/20),0,0.01); g.run("wait 0.3"); got=(yaw()-a+180)%360-180
        if abs(got)>1: k=abs(got/n)
    show("yaw",yaw(),"per count",round(k,4))
g.run("set player Transform.position 598.94,69.11,940.89","wait 1"); face(104); b("axis Vertical 1 2.5","wait 2.7","player"); pic("10-door")
g.run("press Take","wait 5"); b("player"); pic("10-fin"); show("results",G("runresults","_resultsOpen")); show(texts("10-t")[:45])
