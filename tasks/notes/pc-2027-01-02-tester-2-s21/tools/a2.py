# T-2286 step 6: every Animator and Animation in the game, switched-off ones too; which hang under a copy of the dial
RC=S.runner(r); DS=RC+"._dialShow"
NP=int(S.number(g.run("get %s._parts.Count"%DS)[0]))
q=g.run(*["get %s._parts[%d].%s"%(DS,i,f) for i in range(NP) for f in ("Copy.name","Copy.transform.childCount")],errors_ok=True)
show("copies",NP,[(S.value(q[2*i]),S.value(q[2*i+1])) for i in range(NP)])
for k in ("Animator","Animation"):
    l=g.run("type %s 1000000 all max=3000"%k,errors_ok=True,timeout=60)[0]; t=[v for v in l.lines]
    show(k,"error",l.error,"listed",len(t),"first",t[:2],"last",t[-1:]); hit=[v for v in t if re.search(r"HudGui|NGUI|\bHUD\b|HealthBars|Outline|Armor|Stomach|Energy|Stamina",v)]
    show(k,"in the HUD by name",len(hit),hit[:12])
b("inspect %s._parts[0].Copy"%DS)
