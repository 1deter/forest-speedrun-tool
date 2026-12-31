restart("w5-restart",p=False); f.move(g); g.run("tp 655 95.1 -693 270","wait 1"); N3=burnkill(); C3=[k for k in drops(N3) if "Club" in N3[k]]
if C3: g.run("set %s Transform.position 647.00,93.30,-690.6"%C3[0],"wait 1.5")
r.cheats(GodMode=True,NoEnemies=True); show("an own cannibal's club",[(k,pos(k)) for k in C3]); look("w5-before"); rep2("w5"); look("w5-after")
