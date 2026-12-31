m=watch(); show(d.here(r)); g.run(*s.stand(r,r1()["open"]["t"]-0.1))
for w in (1.5,1.5,2,3): g.run("wait %.1f"%w); r.shot("13-open-%d"%int(w*10+(0 if w!=1.5 else len([1 for _ in r.folder.glob("13-open-15.png")])))); show("  ",st()["T"],[ (c[1][-12:],c[3]) for c in cases() if "Spotty" in c[1]])
at("shut","13-shut"); at("open","13-open-again"); show(rel(m,"uitcase")[:5],errs(m)); end()
