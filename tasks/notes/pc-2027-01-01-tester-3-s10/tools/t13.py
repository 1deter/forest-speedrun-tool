# T-0922: the own spot online again, its time in the list and in TOP TIMES at 1 and 3 decimals
t0=time.time(); mk=r.mark(); g.run("tab close","select "+w17.MINE,"wait 0.5"); p.call(r,"UploadSaved",p.handle(r,"_selected")); r.until("sent",lambda:" new, " in r.said(mk) or " refused" in r.said(mk),60)
w17.online(r,w17.MINE); g.run("wait 2.5"); w17.pick(r,w17.MINE)
for n in (1,3): r.option("edit.timer.decimals",n); g.run("wait 0.6"); show(n,[t for t in texts("onl%d"%n) if re.search(r"\d[.:]\d",t)]); r.shot("onl%d"%n)
show("errs",errs(mk),round(time.time()-t0))
