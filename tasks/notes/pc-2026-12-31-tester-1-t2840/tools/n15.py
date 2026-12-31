kind("female"); kind("female_skinny")
def bird():
    b=[(re.search(r"#-?\d+",l).group(0),l.strip()[:90]) for l in g.run("type lb_Bird 200 max=8",errors_ok=True)[0].lines if "#" in l][0]; had=set(roots()); g.run("call %s lb_Bird.die"%b[0],"wait 4",errors_ok=True); n={a:v for a,v in fresh(had).items()}; LEFT["bird"]=n; show("== bird",b,"after",rd("get %s GameObject.activeInHierarchy"%b[0]),*["\n  "+v for v in n.values()])
bird(); r.cheats(NoEnemies=True)
