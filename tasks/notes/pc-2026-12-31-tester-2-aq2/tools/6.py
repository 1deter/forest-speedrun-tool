g.run("release all","tp 740 80 614 270","wait 3"); show(d.here(r))
q=g.run("type GreebleZone all max=6000",timeout=120)[0]; Z=[]
for l in q.lines:
    h=re.match(r"\s*(#-?\d+)",l); a=s.PLACE.search(l)
    if h and a: Z.append((h.group(1),re.sub(r"\s+"," ",l.strip()),tuple(float(v) for v in a.groups())))
show("zones",len(Z))
v=batch(["get %s GreebleZone.Data.GZMid"%z[0] for z in Z]); o=[z for z,k in zip(Z,v) if k=="0"]; show("number 0:",len(o),"no Data:",sum("ERR" in k or k=="null" for k in v))
w=batch([c for z in o for c in ("get %s GameObject.activeInHierarchy"%z[0],"get %s GameObject.scene.name"%z[0],"get %s GreebleZone.currentlyVisible"%z[0])])
P=[(z,w[3*i:3*i+3]) for i,z in enumerate(o)]; N0=[p for p in P if "Pooling" not in p[0][1]]; show("not below Pooling:",len(N0),"of them switched off:",sum(p[1][0]!="True" for p in N0))
from collections import Counter
nm=lambda z: re.sub(r" ?\(?\d+\)?$","",z[1].split(" (")[0].split("/")[-1]); show(Counter((nm(p[0]),p[1][1],p[1][0]) for p in N0).most_common(60))
for p in N0:
    if re.search("Suitcase|FlareCase",p[0][1]): show("  ",p[0][0],p[0][1][-95:],p[0][2],p[1])
keep(zero=[[p[0][0],p[0][2]] for p in N0])
