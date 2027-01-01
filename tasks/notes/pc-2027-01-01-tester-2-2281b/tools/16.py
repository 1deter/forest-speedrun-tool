fl=filed(SV,60,CV); rouse(60); g.run("release all","restore %s-src"%SV,"wait 1",errors_ok=True,timeout=300); es=enemies(90); mp=pair_up(es,fl); hs=[e[0] for e in es]
for w in (3,14,4,3,4): g.run("wait %g"%w); show("  ",st8(hs,mp,fl))
