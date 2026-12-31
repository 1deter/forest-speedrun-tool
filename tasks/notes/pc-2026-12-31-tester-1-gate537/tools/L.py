m=r.mark(); f=x.first(r); g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 1")
out_=[]
g.run("capture e2e-t130-src",timeout=60); time.sleep(1)
for i in range(4):
    g.run("tp %.2f %.2f %.2f 90"%(P1[0]+15,P1[1]+.5,P1[2]+5),"wait 0.7"); k=r.mark(); g.run("restore e2e-t130-src",timeout=120); time.sleep(1.5)
    show("quick",i,"off %.2f m"%x.flat(x.here(r),P1),[l.split("] ",1)[-1][:200] for l in r.said(k).splitlines() if re.search("in place|Load timing|finished|\\[Warning|\\[Error|Exception",l)][:6])
pic("L-quick"); k=r.mark(); t0=time.time(); g.run("restore e2e-t130-src load",timeout=300); r.until("in the world",lambda:e2e.in_game(g),90); time.sleep(3)
show("full load %.1f s"%(time.time()-t0),"off %.2f m"%x.flat(x.here(r),P1),[l.split("] ",1)[-1][:200] for l in r.said(k).splitlines() if re.search("Load timing|finished|\\[Warning|\\[Error|Exception|not found",l)][:14]); pic("L-full")
