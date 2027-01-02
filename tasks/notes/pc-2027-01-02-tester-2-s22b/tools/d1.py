# which animals are about, and their kinds
BB.clean(r); g.run("set static:UnityEngine.Time timeScale 1","tp 650 96 -693 0","wait 2"); q=g.run("type animalHealth 3000 max=40",errors_ok=True)[0].lines; show([l.strip()[:95] for l in q][:30])
