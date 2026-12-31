for n,p in (("A",(642.67,88.94,153.1)),("B",(1048.4,57.11,521.65)),("C",(955.47,84.57,-607.48)),("D",(905.47,141.07,-862.98))):
    g.run("tp %.2f %.2f %.2f 270"%(p[0],p[1]+1,p[2]),"wait 3"); q=g.run("type SuitCase 60 max=60",errors_ok=True)[0]; show(n,d.here(r),[l.strip()[:120] for l in q.lines])
    q=g.run("type GreebleZone 5 max=9")[0]; show("   zone",[l.strip()[:80] for l in q.lines if "uitcase" in l])
