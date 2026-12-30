g.run("tp %.1f %.1f %.1f 270"%(f.X,y+0.3,f.Z),"restart e2e-r9-limb","wait 2.5",timeout=200); show("back",males(80))
a=males(80); v=a[0][0]; b("call %s EnemyHealth.Die"%v,"wait 5")
part=lambda:[l.strip() for l in g.run("type DamageCorpse 80 max=40")[0].lines if re.match(r"\s*#",l)]
D=part(); show("alive",len(males(80)),"parts",len(D)); show(*D[:14],sep="") if False else show("\n".join(D[:14]))
if D:
    p=tuple(float(k) for k in s.PLACE.search(D[0]).groups())
    g.run("tp %.2f %.2f %.2f 270"%(p[0]+2,p[1]+0.8,p[2]),*s.tilt(35)); g.run("wait 1"); pic("corpse")
    arm=[l for l in D if re.search("arm|leg",l.split("(")[0]+l,re.I)] or D
    h=re.match(r"(#-?\d+)",arm[0]).group(1); show("cut",arm[0][:200])
    cutat=here=n9.here(r)
    b("call %s DamageCorpse.CutDown"%h,"wait 1.5"); pic("limb-cut")
    b("type PickUp 5 max=10"); show("parts now",len(part()))
