g.run("tab close","wait 0.4"); six.make(r); x.calm(r); long_(six.LIVE,8); w.dismiss(r) if hasattr(w,"dismiss") else None
show("runs",len(x.files(r).runs(six.LIVE)),x.files(r).runs(six.LIVE)[-1:])
V.page(r,V.REPLAY); i=find("b1v","Auto-hide bar"); pic("b1-before"); show("cfg",S.value(g.run("get %s %s._barAutoHideCfg.Value"%(e2e.PLUGIN,g.mod("practicerun")))[0]))
b_=[round(v) for v in i]; f=fr("b1f"); show([q for q in dir(f) if not q.startswith("_")][:30]); show("row",b_); end()
