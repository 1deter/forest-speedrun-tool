SP="mi-marks3"; PR=lambda q: x.get(r,q)
r.set("practicerun","_replayMarkersCfg.Value","true"); sb.show(r,SP); g.run(*sb.stand(r,18)); sb.view(r,"Free"); g.run("wait 0.8")
f=lp.first(r)
def lab(tag):
    n_=int(PR("_labelCount") or 0); show(tag,"labels",n_,"scale",PR("_labelS"),"px",PR("_labelStyle.fontSize"))
    for i in range(n_): show(" ",i,repr(PR("_labelText[%d].text"%i)),PR("_labelPos[%d]"%i),PR("_labelW[%d]"%i),PR("_labelH[%d]"%i))
q=g.run("call %s._replayCam.Place %.2f,%.2f,%.2f 10 0"%(RU,f.X-2.2,F.Y+2.6 if hasattr(F,"Y") else 97.5,f.Z-6),"wait 1",errors_ok=True); show("place",[b_.error for b_ in q])
lab("1080"); pic("b2-1080"); r.window(2560,1440); g.run("wait 1"); lab("1440"); pic("b2-1440"); r.window(*m.BIG); g.run("wait 0.8"); lab("back"); end()
