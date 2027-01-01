SW="call "+h.path(r,h.HUD+".SwitchTo"); g.run(SW+' "New profile"',"wait 0.5"); h.close(r)
g.run("set %s %s"%(h.path(r,"_resultsOff","mainwindow"),"x"),errors_ok=True)
for s_ in ((1920,1080),(1440,1080)):
    six.place(r,six.FIVE); r.window(*s_); six.west(r,640.5); g.run("wait 0.3"); f=fr("row%d"%s_[0]); o=[]
    for t in f.texts():
        q=t[0]
        if q.text.strip() in ("DELTA","NEXT SPLIT","LAST") and q.ink[1]>600: o.append((q.text.strip(),round(q.ink[0]+q.ink[2]/2-s_[0]/2)))
    show(s_,"middle of each from the screen's middle",o); pic("row-%d"%s_[0]); six.abort(r)
r.window(*m.BIG); g.run(SW+' "Default"',"wait 0.5"); show(errs(mk),round(time.time()-t0))
