exec(open("C:/ForestCopies/t145/tools/A.py").read())
s=r.shared("side_by_side"); x=r.shared("replays"); f=x.first(r); r.cheats(GodMode=True,NoEnemies=True)
W="e2e-t145"
out=s.film(r,W,[(3,("wait 0.1",),"t3")],state={"hands":True}); P1=out["place"]
bad=lambda k,extra="":[l.split("] ",1)[-1][:190] for l in r.said(k).splitlines() if re.search("in place|finished|Restart|\\[Warning|\\[Error|Exception|not found"+extra,l)][:8]
g.run("capture e2e-t145-src",timeout=60); time.sleep(1)
for i in range(4):
    g.run("tp %.2f %.2f %.2f 90"%(P1[0]+15,P1[1]+.5,P1[2]+5),"wait 0.7"); k=r.mark(); g.run("restore e2e-t145-src",timeout=120); time.sleep(1.2)
    show("quick",i,"off %.2f m"%x.flat(x.here(r),P1),bad(k))
for i in range(2):
    g.run("tp %.2f %.2f %.2f 90"%(P1[0]+15,P1[1]+.5,P1[2]+5),"wait 0.5"); k=r.mark(); g.run("restart "+W,timeout=120); r.until("the wait",lambda:f.holding(g),60); d=x.flat(x.here(r),P1); r.shot("restart%d"%i); g.run("axis Vertical 1 0.3","wait 1")
    show("restart",i,"off %.2f m"%d,"clock running",x.running(r),bad(k))
g.run("release all"); k=r.mark(); x.watch(r,W); g.run("wait 1.5"); r.shot("watch"); x.leave(r); time.sleep(1); r.shot("left"); show("watch/leave",e2e.in_game(g),bad(k))
