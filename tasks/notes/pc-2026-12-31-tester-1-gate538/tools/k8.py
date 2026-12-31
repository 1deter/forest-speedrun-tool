def cut(part):
    k=[re.search(r"#-?\d+",l).group(0) for l in g.run("type DamageCorpse 25 all max=60",errors_ok=True)[0].lines if part in l]
    if not k: show("no",part); return
    h1=set(roots()); g.run("call %s DamageCorpse.CutDown"%k[0]); time.sleep(.8); n={k:v for k,v in roots().items() if k not in h1}; show("cut",part,n); return [k for k,v in n.items() if "(Clone)" in v and "inactive" not in v][0]
ARM2=cut("Damage_ArmRight"); place(ARM2,-2.3,-0.4,93.3); g.run("wait 1.5")
mine={k:v for k,v in roots().items() if k not in had0 and re.search("Dummy|RAGDOLL|Arm\\(|Leg\\(|Head\\(",v)}
FROM=(P1[0]-4,P1[1]+1.6,P1[2]+3.0)
def look(pitch=45): g.run("tp %.2f %.2f %.2f 270"%(EYE[0],P1[1],EYE[2]),"wait 0.4",*s.tilt(pitch)); g.run("wait 0.6")
def aim2(): g.run("tp %.2f %.2f %.2f 270"%(EYE[0]+3,P1[1],EYE[2]+3),"wait 0.2")
def round3(tag,leave=lambda:x.leave(r),late=0.5):
    look(); p0={k:pos(k) for k in mine}; pic(tag+"-before"); m=r.mark(); x.watch(r,W); s.view(r,"Free"); aim(45); pic(tag+"-in"); aim(60,180,(P1[0]-3.5,P1[1]+2.5,P1[2]+2.5)); pic(tag+"-in2"); time.sleep(late)
    leave(); look(); pic(tag+"-after"); show("LOG",*["\n  "+l for l in seen(m)]); show("PLACES",*["\n  %s %s -> %s"%(mine[k][:44],p0[k],pos(k)) for k in mine])
round3("s1d")
