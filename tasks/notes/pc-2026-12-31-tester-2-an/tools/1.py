b("get %s %s._url.Value"%(e2e.PLUGIN,g.mod("upload")))
v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set")
y=x.calm(r); show("here",d.here(r)); r.shot("0-start")
q=g.run("type GreebleZone all max=6000",errors_ok=True,timeout=120)[0]; hs=[]
for l in q.lines:
    h=re.match(r"\s*(#-?\d+)\s+(.*)",l); p=s.PLACE.search(l)
    if h and p: hs.append((h.group(1),h.group(2)[:120],tuple(float(v) for v in p.groups())))
on=[]
for i in range(0,len(hs),100):
    for z,v in zip(hs[i:i+100],vals(*["get %s GreebleZone.MpSync"%h[0] for h in hs[i:i+100]])):
        if v=="True": on.append(z)
show("zones",len(hs),"MpSync",len(on))
for z in on: show("  ",z[1])
near=lambda c,w: min((z for z in on if w in z[1]),key=lambda z:math.hypot(z[2][0]-c[0],z[2][2]-c[1]))
a,c=near(CASE,"SuitcaseReal"),near(FLARE,"FlareCase"); keep(case=a[0],flare=c[0],casep=a[2],flarep=c[2],on=[z[0] for z in on]); show(a,c,zones())
b("fields %s GreebleZone"%a[0])
b("tp %.2f %.2f %.2f 270"%(a[2][0]+5,a[2][1]+1.5,a[2][2]),"wait 4"); show(d.here(r),zones()); r.shot("1-case-live")
for K in ("SuitCase","PickUp"): show(K,s.nearest(r,K,12))
b("type SuitCase 12","type Transform 6 max=40")
b("tp %.2f %.2f %.2f 270"%(c[2][0]+5,c[2][1]+1.5,c[2][2]),"wait 4"); show(d.here(r),zones()); r.shot("1-flare-live"); b("type PickUp 12")
