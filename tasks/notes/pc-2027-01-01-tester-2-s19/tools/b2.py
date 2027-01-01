AH=lambda: S.value(g.run("get %s %s._barAutoHideCfg.Value"%(e2e.PLUGIN,g.mod("practicerun")))[0])
def go(tag):
    r.real("click",0.1,598,491); g.run("wait 0.4"); pic("b2-%s-tick"%tag); show(tag,"cfg",AH()); g.run("tab close","wait 0.4"); q=r.mark()
    x.watch(r,six.LIVE); u=time.time(); show("paused?",st())
    if st()["scale"] in ("0","0.0"): g.run(TOG)
    for s_ in (2,7.5):
        g.run("wait %.1f"%max(0.05,s_-(time.time()-u))); pic("b2-%s-%d"%(tag,s_)); show(tag,s_,"T",st()["T"])
    show(tag,[l.split("] ",1)[-1][:110] for l in r.said(q).splitlines() if "the bar" in l]); x.leave(r)
go("off"); V.page(r,V.REPLAY); go("on"); end()
