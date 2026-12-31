m=r.mark()
def quick(tag):
    q=g.run("restore e2e-tao-h2",timeout=120)[0]; show("quick:",(q.error or " | ".join(q.lines))[:100]); t0=time.time()
    for w in (2,8):
        time.sleep(max(0,w-(time.time()-t0))); refind(); a=[z for z in inst(keep()["c"])[1] if "ERR" not in str(z[1]) and e2e.dist(e2e.parse_vec(z[1]),(974.71,61.73,-593.73))<2]
        if a: keep(p4r=a[0][0].split()[0]); o=snap("16-%s-%d"%(tag,w))
        else: show(tag,w,"no case there",zone(keep()["c"])); r.shot("16-%s-%d"%(tag,w)); o=None
    return o
a=quick("alone"); s.show(r,"e2e-tao-sap"); g.run(*jump(3.38),"wait 2"); show("in the replay",zone(keep()["c"]),x.on(r)); c=quick("replay"); show("on",x.on(r),"SAME alone / from the replay:",a==c,d.here(r),errs(m))
