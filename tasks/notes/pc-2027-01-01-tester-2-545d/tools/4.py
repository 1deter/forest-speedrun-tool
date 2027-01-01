b("player"); import pathlib
ks=[l.split("|")[0] for l in (pathlib.Path(r.folder)/"kinds.txt").read_text("utf-8-sig").splitlines()]; show([a for a in ks if any(w in a for w in("Floor","Wall","Dock","Found","Stair","Shelter"))])
B=r.shared("buildings"); f=pathlib.Path(r.folder)/"h.txt"; r.cheats(GodMode=True,NoEnemies=True); g.run(B.probe("Stand",636,-711,0),"wait 4"); b("player"); pic("4-plot")
show(g.run(B.probe("Heights",636,-711,300,30,str(f).replace("\\","/")),errors_ok=True)[0].lines)
H={tuple(map(float,l.split("|")[:2])):float(l.split("|")[2]) for l in f.read_text("utf-8-sig").splitlines()}
show("shore",sorted((round(((x-636)**2+(z+711)**2)**.5),x,z,h) for (x,z),h in H.items() if 38<h<42.5)[:6]); show([(x,z,h) for (x,z),h in H.items() if abs(x-636)<45 and abs(z+711)<45])
