go(SID,"n3",poke=60,picw=True)
t0=time.time(); g.run("restore %s-src load"%SID,timeout=300); show("full load %.1f s"%(time.time()-t0)); g.run("wait 1")
go(SID,"n4-full",poke=60,picw=True)
