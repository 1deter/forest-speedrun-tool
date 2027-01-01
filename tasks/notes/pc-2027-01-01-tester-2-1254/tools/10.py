f=r.shared("replays").first(r); g.run("release all","restart "+SID,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 3")
aw=lambda: [(n[:18],v["root"][:12],v["base"][:14],v["fsm"][:10]) for n,v in ((n,read(h)) for h,n,p in enemies(400)) if "sleeping" not in v["fsm"]]
show("awake in the wait",aw()[:3]); g.run("axis Vertical -1 0.3","wait 5"); show("awake in the run",aw()[:3])
h=[e for e in enemies(40) if e2e.dist(e[2],(535.7,53.9,-13.2))<1][0]; H="get %s EnemyHealth.Health"%h[0]
show("before",g.run(H)[0].lines,read(h[0])["fsm"])
g.run(*S.before_it(h[2],1.5,5),"wait 0.8"); pic("s3-0")
for k in range(3):
    r.real("click",0.15,960,540); g.run("wait 1"); v=read(h[0]); show(k,g.run(H)[0].lines,v["fsm"],v["sleepBOOL"],v["pos"])
    if k==0: pic("s3-1")
g.run("wait 2"); pic("s3-2"); v=read(h[0]); show(v["fsm"],v["sleepBOOL"],v["pos"],g.run(H,"get player PlayerStats.Health")[1].lines)
show([(n[:18],read(a)["fsm"]) for a,n,p in enemies(60)])
