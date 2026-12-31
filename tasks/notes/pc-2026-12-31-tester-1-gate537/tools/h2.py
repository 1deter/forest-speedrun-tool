m6=s.show(r,"e2e-fireH"); s.view(r,"FirstPerson"); G=("h1","h2","h3"); R_="set %s._clock.T %.3f"
for n in G: g.run(*s.stand(r,o6["at"][n]["t"])); pic("h-jump-"+n)
a,z=o6["at"]["h1"]["t"]-1,o6["at"]["h3"]["t"]+1
def drag(a,z,n=25): g.run(*[q for i in range(n) for q in (R_%(s.runner(r),a+(z-a)*i/(n-1)),"wait 0.05")])
for i,n in enumerate(G): drag(a if i%2==0 else z,o6["at"][n]["t"]); pic("h-drag-"+n)
s.played(r,o6["at"]["h2"]["t"],2); pic("h-played-h2")
x.leave(r); show("log",bad(m6)[-5:])
