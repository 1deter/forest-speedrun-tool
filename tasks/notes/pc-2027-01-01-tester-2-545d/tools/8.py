import re
B=r.shared("buildings"); k=r.mark(); x,z=480,-560
show([B.said(a)[-100:] for a in g.run(B.probe("Stand",x,z-4,0),"wait 1",B.probe("Make","Floor"),"wait 0.5",B.probe("Aim",x,z,37),"wait 0.2",B.probe("Place"),"wait 2.5",errors_ok=True) if a.cmd.startswith("call")]); show([l.split("] ",1)[-1][:190] for l in r.said(k).splitlines() if "Replay: " in l],errs(k))
yaw=lambda: float(re.search(r"yaw (-?[\d.]+)"," ".join(g.run("player")[0].lines)).group(1))
def face(want):
    c=0.05
    for _ in range(8):
        a=yaw(); d=(want-a+180)%360-180
        if abs(d)<4: break
        n=max(-1500,min(1500,d/c)); r.real("move",0,20,int(n/20),0,0.01); g.run("wait 0.3"); got=(yaw()-a+180)%360-180
        if abs(got)>1: c=abs(got/n)
    show("yaw",yaw())
d=r.shared("14_cave_doors"); k=r.mark(); g.run("set player Transform.position 598.94,69.11,940.89","wait 4"); face(104); b("axis Vertical 1 2.5","wait 2.7"); pic("8-door"); K("12",0.6); show("walking",d.walking(r)); d.through(r); pic("8-in"); b("player")
g.run("wait 1.5","axis Vertical -1 1.5","wait 1.7"); pic("8-back"); K("12",0.6); show("walking",d.walking(r))
if d.walking(r): d.through(r,inside=False)
pic("8-out"); b("player"); show([l.split("] ",1)[-1][:170] for l in r.said(k).splitlines() if "cave" in l.lower() and "Bridge" not in l][:12],errs(k))
