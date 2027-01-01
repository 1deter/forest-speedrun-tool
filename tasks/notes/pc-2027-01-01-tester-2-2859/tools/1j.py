SP=[(535.7,53.9,-13.2),(529.1,53.2,-8.9),(538.9,53.4,-19.4),(528.4,53.3,-14.0),(524.7,53.5,-32.6)]
g.run("tp 545 56 -13 270","wait 1")
roots={n:h for h,n in [(m_.group(1),m_.group(2)) for l in g.run("type mutantFollowerFunctions all max=40")[0].lines for m_ in [re.match(r"\s*(#-?\d+)\s+(\S+)",l)] if m_]}
al=[(h,n,p,read(h)["fsm"]) for h,n,p in enemies(5000)]; show([(n[7:],[round(c) for c in p],f_[:12]) for h,n,p,f_ in al])
sl=[a for a in al if "sleeping" in a[3] and a[1] in roots][:5]
for (h,n,p,_),q in zip(sl,SP): g.run("set %s Transform.position %.2f,%.2f,%.2f"%((roots[n],)+q),errors_ok=True)
g.run("wait 12"); show([(n[7:],[round(c,1) for c in p],read(h)["fsm"][:12],read(h)["base"][:14],read(h)["rand"]) for h,n,p in enemies(140)])
pic("camp")
