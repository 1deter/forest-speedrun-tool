# the own spot sent to the local site, then ONLINE with it picked
t0=time.time(); w17.ready(r); show("ready",round(time.time()-t0)); r.window(*m.BIG); r.shared("run_report").sending(r); r.site.times.pop(w17.MINE,None)
g.run("tab close","select "+w17.MINE,"wait 0.5"); mk=r.mark(); p.call(r,"UploadSaved",p.handle(r,"_selected"))
r.until("sent",lambda:" new, " in r.said(mk) or " refused" in r.said(mk),90); w17.online(r,w17.MINE); g.run("wait 2.5"); w17.pick(r,w17.MINE)
show("url",r.site.url,[l[22:200] for l in r.said(mk).splitlines() if " new, " in l]); find("own","DELETE ONLINE"); r.shot("own"); show("errs",errs(mk),round(time.time()-t0))
