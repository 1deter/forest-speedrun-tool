k=keep(); have=s.nearest(r,"SuitCase",60)
show("closed ones",have)
for h,p in have[:6]: b("inspect %s"%h)
for n in ("case","flare"):
    for a in inst(k[n])[1]: 
        h=a[0].split()[0]; q=g.run("inspect %s"%h)[0]; show(n,a[:2],[l.strip()[:90] for l in q.lines if "trigger" in l or "Interior" in l or "Lid" in l])
    b("get %s GreebleZone.InstanceData[0]"%k[n],"fields %s GreebleZone.InstanceData[4]"%k[n])
if have: b("fields %s SuitCase"%have[0][0])
