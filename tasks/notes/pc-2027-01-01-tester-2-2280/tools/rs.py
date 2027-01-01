f=r.shared("replays").first(r)
def tail(a): return [re.sub(r"^\[\w+ *: *ForestOverlay\] ","",l) for l in a.splitlines() if re.search(r"world waits|in place: done|laid down|asleep on|held at the start|waits for",l) and "Bridge #" not in l]
def restart(tag,pre=(),pics=False,wait=4,go=True,sid=SID):
    mk=r.mark(); g.run("release all",*pre,timeout=60); t0=time.time(); g.run("restart "+sid,timeout=300); r.until("wait",lambda: f.holding(g),60); t1=time.time()-t0; g.run("wait %g"%wait)
    q=[(n.split("_")[1][:3],read(h)) for h,n,p in enemies(60)]; ok=sum(v["vis"][:4]=="True" for n,v in q)
    if pics or ok<5: pic(tag)
    a=r.said(mk); show(tag,"holding after %.1f s"%t1,"animEnabled",ok,"of",len(q),[(n,v["base"][4:10],v["rand"],v["vis"][:5],v["fsm"][:8]) for n,v in q])
    show("   wait |",[k for k in ("world waits",) if k in a],"stopped" if g.get("static:UnityEngine.Time","timeScale")[:1]=="0" else "runs")
    if go:
        show("   wait fsm",[v["fsm"] for n,v in q])
        m2=r.mark(); g.run("axis Vertical -1 0.3","wait 5"); pic(tag+"-run") if pics else None
        show("   log |",re.findall(r"positions:.*",r.said(m2))[:1])
        show("   run turns",[(n.split("_")[1][:3],read(h)["base"][4:10]) for h,n,p in enemies(60)])
    show("   errors",errs(mk)[:3])
