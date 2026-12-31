for i in range(2):
    g.run("tp %.2f %.2f %.2f 90"%(P1[0]+15,P1[1]+.5,P1[2]+5),"wait 0.5"); k=r.mark(); g.run("restart e2e-fireA",timeout=120); r.until("the wait",lambda:f.holding(g),60); d=x.flat(x.here(r),P1); pic("M-restart%d"%i); g.run("axis Vertical 1 0.3","wait 1.5")
    show("restart",i,"off %.2f m"%d,"clock running",x.running(r),[l.split("] ",1)[-1][:180] for l in r.said(k).splitlines() if re.search("Restart|done in|\\[Warning|\\[Error|Exception",l)])
g.run("release all")
