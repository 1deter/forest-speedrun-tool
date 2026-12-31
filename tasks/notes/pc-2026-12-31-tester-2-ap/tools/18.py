for n in range(5):
    rd("load %d before"%n); t0=time.time(); q=g.run("restore e2e-tap-q1",timeout=120)[0]; t1=time.time(); show("  load",n,"answered after %.1f s"%(t1-t0),(q.error or " | ".join(q.lines))[:110])
    for w in (0.5,1,3,8):
        time.sleep(max(0,w-(time.time()-t1))); rd("load %d +%s"%(n,w))
