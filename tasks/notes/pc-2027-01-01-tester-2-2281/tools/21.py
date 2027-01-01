AT=(545.0,55.0,-13.0); S2="e2e-t2281-sleep"; G0="call %s Animator.GetCurrentAnimatorStateInfo 0"
b("get %s-none x"%S2) if False else None
g.run("release all","restore %s-src"%S2,"wait 4",errors_ok=True,timeout=90); pic("p-quick"); show("quick, 4 s",[read(h) for h,n,p in enemies(60)])
for tag,up in (("p-plain",0),("p-upset",1),("p-upset2",1)):
    upset() if up else None
    mk=r.mark(); g.run("release all","select "+S2); g.run("restart "+S2,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 1.5"); pic(tag+"-wait")
    show(tag,"wait",[{k:v[:70] for k,v in read(h).items()} for h,n,p in enemies(60)]); g.run("axis Vertical -1 0.1","wait 0.4"); pic(tag+"-go"); g.run("wait 3"); pic(tag+"-3s"); show("   +3 s",[{k:v[:60] for k,v in read(h).items()} for h,n,p in enemies(60)]); show("   log",re.findall(r"\d+ of \d+ laid down.{0,90}|\d+ woken as they were placed.{0,60}|\d+ not spawned",r.said(mk)))
