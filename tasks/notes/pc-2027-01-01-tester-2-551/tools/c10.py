kinds(); sk=skin(); slay(sk); g.run("wait 8"); world("lone one 8 s dead"); mk=r.mark()
q=g.run("release all","restore %s-src"%SV,"type spawnMutants 60 max=8",errors_ok=True,timeout=300)[2]; h=[l.split()[0] for l in q.lines if "(again)" in l]; show("again",h,[l.strip()[:80] for l in q.lines])
for z in range(4):
    if h: show([(S.value(x_) if not x_.error else "E") for x_ in g.run(*["get %s spawnMutants.%s"%(h[0],k) for k in ("amount_skinny_pale","amount_pale","allMembers.Count")],"wait 0.5",errors_ok=True)[:3]])
g.run("wait 2"); world("after"); kinds(); pic("c10"); show("   log",re.findall(LOGX+r"|\d+ of another kind.{0,60}|\d+ family gone.{0,40}",r.said(mk)),errs(mk)[:3])
for e in enemies(150): slay(e[0])
g.run("wait 9"); world("all dead 9 s"); pic("c10-alldead"); ql("q4 both families dead"); kinds(); ql("q5 no kill"); kinds(); pic("c10-after-both")
