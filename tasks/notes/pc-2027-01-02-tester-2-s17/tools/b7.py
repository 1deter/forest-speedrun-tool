SID="tst-caps3"; out=S.known(r,SID); WL=re.compile(r"Replay world: the run changed[^\r\n]*")
WS="%s._worldStage"%S.runner(r)
def lives(t): show(t,[(" ".join(q.lines) if not q.error else q.error)[:170] for q in g.run("get %s._missing.Count"%WS,"get %s._placed.Count"%WS,"get %s._actors[0].Live"%WS,"get %s._actors[0].Hide"%WS,errors_ok=True)])
for tag,w in (("m17",(-382.9,131,1415)),("m60",(-340,135,1415))):
    g.run("restart tst-caps2","wait 1","axis Vertical 1 0.2","wait 0.3","release all",timeout=300); g.run("tp %.1f %.1f %.1f 270"%w,"wait 5")
    show(tag,"own",[q.strip()[:120] for q in g.run("type LOD_Base 90 max=600",errors_ok=True)[0].lines if "LibertyCap" in q])
    mk=S.show(r,SID); show(WL.findall(r.said(mk))); lives("start"); S.view(r,"FirstPerson")
    for n in ("capB-stands","capB-gone"): g.run(*S.stand(r,out["at"][n]["t"]),"wait 1.5"); r.shot(tag+"-"+n); lives(n)
    S.over(r,mk); show(errs(mk)[:4])
