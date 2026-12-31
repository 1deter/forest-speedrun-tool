m5=s.show(r,"e2e-fireG"); s.view(r,"FirstPerson"); G=("g1","g2","g3","g4")
for n in G: g.run(*s.stand(r,o5["at"][n]["t"])); pic("g-jump-"+n)
for n in G: s.played(r,o5["at"][n]["t"],2); pic("g-played-"+n)
a,z=o5["at"]["g1"]["t"]-1,o5["at"]["g4"]["t"]+1; R_="set %s._clock.T %.3f"
for d in range(2):
    ts=[a+(z-a)*i/24 for i in range(25)]; ts=ts if d==0 else ts[::-1]
    g.run(*[q for t in ts for q in (R_%(s.runner(r),t),"wait 0.05")]); pic("g-drag%d"%d)
g.run(*s.stand(r,o5["at"]["g2"]["t"])); pic("g-drag2"); x.leave(r); show("log",bad(m5)[-5:])
