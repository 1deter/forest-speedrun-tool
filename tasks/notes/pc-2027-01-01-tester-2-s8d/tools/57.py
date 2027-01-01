# its replay, first person, beside the run
t0=time.time(); SQ="e2e-r33-stew"; o=S.known(r,SQ); show("own before",potinfo()); mk=S.show(r,SQ); S.view(r,"FirstPerson")
for n in ("st-empty","st-one","st-two","st-off"): g.run(*S.stand(r,o["at"][n]["t"]),"wait 0.8"); r.shot("rp-"+n)
S.view(r,"ThirdPerson"); g.run(*S.stand(r,o["at"]["st-two"]["t"]),"wait 0.8"); r.shot("rp-third"); S.view(r,"Free"); g.run("wait 0.8"); r.shot("rp-free")
x.leave(r); g.run("wait 1.5"); show("own after",potinfo(),"cards left",[l[:100] for l in g.run("find ForestOverlay_Card",errors_ok=True)[0].lines][:3]); show([l[l.find("Replay cards"):][:420] for l in r.said(mk).splitlines() if "Replay cards" in l],errs(mk)[:3],"s",round(time.time()-t0))
