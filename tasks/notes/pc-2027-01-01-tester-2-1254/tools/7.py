f=r.shared("replays").first(r)
for k in range(4):
    mk=r.mark(); g.run("release all","restart "+SID,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 6")
    ts=g.run("get static:UnityEngine.Time timeScale")[0].lines; es=enemies(60)
    q=[(n.replace("mutant_","").replace("(Clone)",""),read(h)) for h,n,p in es]
    show(k,"scale",ts[0][-20:],[(n,v["vis"][:5],v["base"][4:11],v["rand"],v["fsm"][:10]) for n,v in q]); pic("r%d"%k)
    show("\n".join(re.sub(r"^\[Info +:ForestOverlay\] ","",l)[:260] for l in r.said(mk).splitlines() if re.search(r"world waits|in place: done|families|member|setup run|laid",l)))
    g.run("axis Vertical -1 0.3","wait 6.5"); show("   ","\n".join(re.findall(r"\d+ of \d+ asleep[^|]*",r.said(mk)))[:400])
