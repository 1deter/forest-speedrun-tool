def z0():
    q=g.run("type GreebleZone all max=6000",timeout=120)[0]; Z=[]
    for l in q.lines:
        h=re.match(r"\s*(#-?\d+)",l); a=s.PLACE.search(l)
        if h and a and "Pooling" not in l: Z.append((h.group(1),a.group(0)))
    v=batch(["get %s GreebleZone.Data.GZMid"%z[0] for z in Z]); return {z[0]:z[1] for z,k in zip(Z,v) if k=="0"},len(Z)
def cave(r,out): g.run("tp 1283.92 -70.59 612.88","wait 6"); show("run in",d.here(r))
def back(r,out): g.run("tp 1047 51.3 522.6 270","wait 3")
s.film(r,"e2e-tap-r3",[(1,cave,"cave"),(1,back,"back"),(0,("wait 1",),"end")]); g.run("wait 2"); a,n=z0(); show("before",len(a),"of",n)
A=s.known(r,"e2e-tap-r3")["at"]; m=s.show(r,"e2e-tap-r3"); s.view(r,"FirstPerson"); g.run(*s.stand(r,A["cave"]["t"]-0.1)); g.run("wait 3"); r.shot("16-cave"); g.run(TOG,"wait 6.5"); show(st()["T"]); end(); g.run("wait 3"); c,n2=z0(); show("after",len(c),"of",n2,"gone objects",len(set(a)-set(c)),"new objects",len(set(c)-set(a))); show([a[k] for k in set(a)-set(c)][:8]); show(rel(m,"Replay start")[:1],rel(m,"plant zone")[:1],errs(m))
