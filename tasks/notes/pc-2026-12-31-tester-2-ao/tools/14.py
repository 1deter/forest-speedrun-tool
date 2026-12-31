m=r.mark(); g.run("capture e2e-tao-half","wait 3",timeout=60)
def after(tag):
    refind(); near=[a for a in inst(keep()["c"])[1] if "ERR" not in str(a[1]) and e2e.dist(e2e.parse_vec(a[1]),(974.71,61.73,-593.73))<2]
    if near: keep(p4r=near[0][0].split()[0])
    else: show(tag,"NO CASE THERE")
    return snap(tag)
a=after("14-captured")
def quick():
    q=g.run("restore e2e-tao-half","wait 3",timeout=120)[0]; show("quick:",(q.error or " | ".join(q.lines))[:100])
quick(); c=after("14-quick-alone")
s.show(r,"e2e-tao-sap"); g.run(*jump(3.38),"wait 2"); show("in the replay",zone(keep()["c"]),x.on(r)); quick(); show("on",x.on(r)); e=after("14-quick-from-replay"); show(errs(m)); show("alone == from replay:",c==e,"captured == quick:",a==c); show(d.here(r),[l.split("] ",1)[-1][:140] for l in r.said(m).splitlines() if "uick" in l][:6])
