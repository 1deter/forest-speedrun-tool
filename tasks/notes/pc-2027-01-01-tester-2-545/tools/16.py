beside(); T0=there("before WATCH"); p=(-18.15,250.03,-1671.37); incave(); m=r.mark()
q=g.run(UT+"time","call %s %s.ToggleReplayCamera"%(e2e.PLUGIN,g.mod(x.RUN)),"wait 0.8","tp %.2f %.2f %.2f 270"%(p[0]+1.3,p[1]+2.4,p[2]),"wait 1",*s.tilt(62),"wait 0.3","press Take",UT+"time","wait 0.8"); v=[float(s.value(a).split()[0]) for a in q if a.cmd==UT+"time"]
show("pressed Take %.1f s of game time after ESC"%(v[1]-v[0])); r.shot("16-taken"); T1=there("taken"); g.run("wait 5"); there("5 s later"); compact("marks:"); show(lines54(m),errs(m))
far(12); compact("1.7 km off:"); show("   he",feet()[0]); T2=visit("back at the camp"); compact("marks there:"); show("   things:","AS TAKEN" if T1==T2 else "DIFFER")
