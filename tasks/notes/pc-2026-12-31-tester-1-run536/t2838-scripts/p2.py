W2="e2e-fireB"
W=W2
if "p" not in dir(): p=None
out=s.film(r,W,[(20,("wait 0.1",),"t20")],state=None); show("film",out["at"]); p=out["place"]
g.run("tp %.2f %.2f %.2f 270"%tuple(p),"wait 1.5"); try1("s2",(0.3,2,5,9))
