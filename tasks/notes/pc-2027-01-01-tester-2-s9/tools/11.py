t0=time.time(); sid="e2e-s9-guns"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson")
for n in ("stone-flies","flare-flies","flare-later","house","unpaused"):
    g.run(*S.stand(r,out["at"][n]["t"])); r.shot("rep-"+n); show(n,[l.strip()[:120] for l in g.run("find ForestOverlay_Prop")[0].lines][:3])
# back and forth, by small and large steps, over the flare
T=out["at"]["flare-flies"]["t"]
for t in (T+6,T,T-3,T+2,T+2.1,T+2.2,T+1.9,T+30,T): show(round(t-T,1),[l.strip()[:90] for l in g.run(*S.stand(r,t),"find ForestOverlay_Prop")[-1].lines][:2])
show([l[22:240] for l in r.said(mk).splitlines() if "Replay props" in l or "[Warning" in l])
show("words",texts("rep-words"))
x.leave(r); b("find ForestOverlay_Prop"); show("errs",errs(mk)); show("s",round(time.time()-t0))
