DSN='_dialShow'
# the whole first line, what the copies are, which are on
show([l for l in r.said(mk).splitlines() if "blink with" in l][0][:900])
DS=S.runner(r)+"."+DSN
NP=int(S.number(g.run("get %s._parts.Count"%DS)[0]))
q=g.run(*["get %s._parts[%d].%s"%(DS,i,f) for i in range(NP) for f in ("Copy.name","Copy.activeInHierarchy","Draws.color")],errors_ok=True)
PN=[(i,S.value(q[3*i]),S.value(q[3*i+1]),q[3*i+2].error or S.value(q[3*i+2])) for i in range(NP)]
for p_ in PN: show(p_)
b("get %s._stands"%DS,"get %s._blinks.Count"%DS,"get %s._stopped.Count"%DS)
