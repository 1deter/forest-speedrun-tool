g.run("restart e2e-r9-limb","wait 2.5",timeout=200); f35.awake(r); show("back",males(80), "NoEnemies", g.get("static:Cheats","NoEnemies"))
v,p=males(80)[0]
g.run("tp %.2f %.2f %.2f 270"%(p[0]+2.5,p[1]+0.5,p[2]),*s.tilt(10)); f35.angry(r); g.run("wait 1.5")
b("get %s EnemyHealth.enabled"%v,"get %s EnemyHealth.hitBlock"%v,"get %s EnemyHealth.deadBlock"%v)
b("set %s EnemyHealth.Health 1"%v,"call %s EnemyHealth.Hit 5"%v,"wait 1"); pic("hit-near")
b("get %s EnemyHealth.Health"%v,"wait 5")
D=part=[l.strip() for l in g.run("type DamageCorpse 80 max=40")[0].lines if re.match(r"\s*#",l)]
show("alive",males(80),"parts",len(D)); show("\n".join(D[:12]))
if D:
    q=tuple(float(k) for k in s.PLACE.search(D[0]).groups())
    g.run("tp %.2f %.2f %.2f 270"%(q[0]+2,q[1]+0.8,q[2]),*s.tilt(35)); g.run("wait 1"); pic("corpse")
    arm=[l for l in D if re.search("arm|leg",l,re.I)] or D; h=re.match(r"(#-?\d+)",arm[0]).group(1); show("cut",arm[0][:200])
    b("call %s DamageCorpse.CutDown"%h,"wait 1.5"); pic("limb-cut"); b("type PickUp 6 max=10","type DamageCorpse 80 max=2")
    at2=n9.here(r)
    g.run("restart e2e-r9-limb","wait 3",timeout=200)
    show("after RESTART: alive",males(80)); b("type DamageCorpse 80 max=5","find Dummy 80 max=5")
    g.run("tp %.2f %.2f %.2f 270"%at2,*s.tilt(35)); g.run("wait 1"); pic("limb-restart"); b("type PickUp 6 max=10")
