W=s.known(r,"e2e-tao-sap")["at"]["walked"]["t"]; m=r.mark(); C=x.first(r).CAMERA.replace("get ","")
for n,t in (("3m",1.2),("6m",0.6)):
    g.run(*jump(t),"wait 3"); show(n,"from t",t,"camera",vals("get "+C)); sap("before"); r.shot("3-from"+n)
    g.run(*jump(W),"wait 1.5"); r.shot("3-"+n); show("  after",st()); sap("after")
    g.run(*jump(t),"wait 3"); g.run(*jump(W)); show("  again:",world(3,0.05)); show("  ",st())
show(errs(m))
s.played(r,W,3.0); r.shot("3-played"); sap("played"); show(st())
