m=r.mark(); g.run(*s.STASH); g.run(s.equip(s.AXE),"wait 2"); c=re.search(r"(#-?\d+)"," ".join(g.run("type BurnableCloth 5 all max=10")[0].lines)).group(1)
show(g.run("call %s BurnableCloth.EnableBurnableCloth"%c,errors_ok=True)[0].error); g.run("wait 1")
for _ in range(4):
    g.run("hold Lighter 1.2","wait 3")
    if burns()=="True": break
show("lit again",burns()); r.shot("26-lit")
if burns()=="True":
    cave(); fuel(900); wc(); look("26-axe"); show("diff",diff("26-axe-player","19-empty-player"),diff("26-axe-free","19-empty-free")); end(); r.shot("26-esc"); g.run("wait 1"); r.shot("26-esc1"); show(lum("26-lit"),lum("26-esc"),lum("26-esc1"),errs(m))
for K in ("BurnableItem","BurnableCloth"):
    q=g.run("type %s all max=40"%K,errors_ok=True)[0]; show(K,*[re.sub(r"\s+"," ",l)[:130]+"\n" for l in q.lines])
