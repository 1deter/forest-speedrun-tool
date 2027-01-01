for sid,ts in (("e2e-t1603-change2",(2,6,10,14,18,23)),("e2e-t1603-nolines",(3,20))):
    S.show(r,sid)
    for t_ in ts: g.run(*S.stand(r,t_),"wait 0.4"); pic("rp-%s-%02d"%(sid[-4:],t_))
g.run("tab close",errors_ok=True)
