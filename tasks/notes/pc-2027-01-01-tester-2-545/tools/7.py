fresh(); x.calm(r)
q=g.run("type GreebleZone all max=6000",timeout=120)[0]; Z=[]
for l in q.lines:
    h=re.match(r"\s*(#-?\d+)",l); a=s.PLACE.search(l)
    if h and a and "Pooling" not in l: Z.append((h.group(1),re.sub(r"\s+"," ",l.strip())[-90:],tuple(float(v) for v in a.groups())))
v=batch(["get %s GreebleZone.Data.GZMid"%z[0] for z in Z]); o=[z for z,k in zip(Z,v) if k=="0"]
w=batch([c for z in o for c in ("get %s GameObject.scene.name"%z[0],"get %s GreebleZone.InstanceCount"%z[0])]); S=[(z,w[2*i],w[2*i+1]) for i,z in enumerate(o)]
T=[a for a in S if "WorldStory" in a[1] or "Greebles" in a[1]]; show(len(o),"with 0;",len(T),"in the two scenes")
for z,c,n in T:
    if "WorldStory" in c or re.search("Horse|Fire",z[1]): show(z[0],c[9:],"n",n,z[2],z[1][:60])
