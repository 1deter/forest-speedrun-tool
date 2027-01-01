# a Quick load and a Full load of one state, the log after each, and the log since the game's start
mk=r.mark(); g.run("tp 650 96 -693","wait 2","capture e2e-7-load-src",timeout=240); src=e2e.CONFIG/"savestates"/"e2e-7-load-src.fosave"; r.until("the capture",src.exists,20)
def pos(): return nums(g.run("get player Transform.position")[0])
p0=pos()
for n,l in (("quick","restore e2e-7-load-src"),("full","restore e2e-7-load-src load")):
    g.run("tp 620 97 -700","wait 1.5"); k=r.mark(); a=time.time(); g.run(l,"wait 1.5",timeout=300); show(n,round(time.time()-a,1),"s; asked",p0,"stands",pos(),errs(k)); r.shot("load-"+n)
show([x[-200:] for x in r.said(mk).splitlines() if re.search(r"(?i)restor|load (done|took|finished)|savestate",x)][-10:])
e2e.remove([src])
