g.run("tp %.1f %.1f %.1f 270"%(f.X,y+0.3,f.Z),"restart e2e-r9-limb","wait 3",timeout=200)
a=males(); show("alive after a RESTART",a, [g.get(h,"EnemyHealth.Health") for h,_ in a])
v=a[0][0]
g.run("call %s EnemyHealth.Hit 500"%v,"wait 4",errors_ok=True)
D=s.nearest(r,"DamageCorpse",60); show("alive",len(males()),"corpse parts",len(D))
b("type DamageCorpse 60 max=12")
if D:
    p=D[0][1]; show(p)
    g.run("tp %.2f %.2f %.2f 270"%(p[0]+2.2,p[1]+0.6,p[2]),*s.tilt(30)); g.run("wait 1"); pic("corpse")
    lab=[l.strip() for l in lines("type DamageCorpse 60 max=12")] if "lines" in globals() else [l.strip() for l in g.run("type DamageCorpse 60 max=12")[0].lines]
    arm=[l for l in lab if re.search("arm|leg",l,re.I)] or lab
    h=re.match(r"(#-?\d+)",arm[0]).group(1); show("cut",arm[0][:200])
    g.run("call %s DamageCorpse.Hit 100"%h,"wait 1.5",errors_ok=True); pic("limb-cut")
    b("type PickUp 8 max=10","type DamageCorpse 60 max=12")
