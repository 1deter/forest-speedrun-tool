# the three made in 18: what they are, then to sleep on the spot
r.step="19"
def st(h): return " ".join(g.run("get %s mutantScriptSetup.pmSleep.ActiveStateName"%h,errors_ok=True)[0].lines)[-30:]
v=men(70); show([(round(d),h,st(h)) for d,h,p in v])
for d,h,p in v:
    q=g.run("get %s Transform.parent.gameObject"%h,errors_ok=True)[0].lines; m_=re.search(r"#-?\d+"," ".join(q)); rt=m_.group(0) if m_ else None
    show(h,rt,[q_.error or q_.lines[:1] for q_ in g.run("set %s mutantScriptSetup.pmSleep.FsmVariables.Vector3Variables[1].Value %.2f,%.2f,%.2f"%((h,)+tuple(p)),"call %s mutantFollowerFunctions.switchToSleep"%rt,errors_ok=True)])
g.run("wait 8"); show("8 s later",[(round(d),h,st(h)) for d,h,p in men(70)]); r.shot("sleepers")
