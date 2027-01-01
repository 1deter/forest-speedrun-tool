m=r.mark(); t0=time.time()
for i in range(6):
    show("load %d:"%(i+1),ld(),"at %.1f s"%(time.time()-t0)); g.run("wait 2.5"); c8("  "); r.shot("2-load%d"%(i+1))
show("done/hitches",tm(m),errs(m))
