t0=time.time(); mk=r.mark()
show("own by spot",L.do(r,"spot "+six.FIVE,1,2)); K("3c",1); onpage("step 6"); pic("h6"); show(table("h6w")[:12]); K("3c",0.5)
for n_ in (2,1):
    r.option("edit.timer.decimals",n_); r.option("edit.results.decimals",n_)
    for k,st in enumerate((0.5,0.0)):
        six.ride(r,six.FIVE,st); show(n_,k,"results",res()); closeres(); pic("h%d%dp"%(n_,k)); p.show(r,six.FIVE); show("page",table("h%d%dw"%(n_,k))[4:28]); g.run("tab close")
show("errs",errs(mk),round(time.time()-t0))
