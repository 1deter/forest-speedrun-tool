HUM="e2e-r35-humans"
def came(r, out):
    f35.awake(r); g.run("wait 1")
    for i in range(6):
        have=[e for e in enemies(60)]
        males=[e for e in have if re.search(r"mutant_male", e[2])]; fem=[e for e in have if re.search("mutant_female", e[2])]
        if males and fem: break
        f35.call(r, "female" if males else "male", 6); g.run("wait 2")
    f35.angry(r)
    out["who"]=[e[2] for e in enemies(60)]
    out["m"]=[e[0] for e in enemies(60,"mutant_male")][:1]; out["f"]=[e[0] for e in enemies(60,"mutant_female")][:1]
def snap(key, name, d=2.6):
    def act(r,out):
        if not out[key]: return
        g.run(*face(out[key][0], d)); s.moment(r,out,name)
    return act
def blood(r,out):
    for h in out["m"]+out["f"]:
        g.run("call %s EnemyHealth.setSkinDamage 1"%h, "call %s EnemyHealth.setSkinDamage 2"%h, "call %s EnemyHealth.takeDamage 0"%h, "call %s EnemyHealth.Hit 4"%h, "wait 0.3", errors_ok=True)
def swing(r,out):
    if not out["m"]: return
    for _ in range(3): g.run(*face(out["m"][0],1.6), "press Fire1 5", "wait 0.9", errors_ok=True)
out = s.film(r, HUM, [(1.5,came,None),(0,snap("m","m-clean"),None),(0,snap("f","f-clean"),None),(0,blood,None),(0,snap("m","m-hit"),None),(0,snap("f","f-hit"),None),(0,swing,None),(0,snap("m","m-axe",3),None),(0,("wait 0.5",),"end")], state={"hands":True})
r.cheats(NoEnemies=True)
show("came:", *out.get("who",[])); show("moments", {k:round(v["t"],2) for k,v in out["at"].items()}); show(*out["said"])
mark=s.show(r,HUM)
s.beside(r,out,[n for n in ("m-clean","f-clean","m-hit","f-hit","m-axe") if n in out["at"]],"male and female, clean then hit",crop=None)
show(*[l for l in r.said(mark).splitlines() if "Replay actors" in l or "tint" in l])
s.over(r,mark)
