beside(); T0=there("before WATCH"); p=(-18.15,250.03,-1671.37); incave(); m=r.mark(); TM="get %s Inventory.AmountOf 42"%L
TK=[c for k in (62,52,70) for c in (*s.tilt(k),"wait 0.25","press Take",UT+"time","wait 0.25")]
q=g.run(UT+"time","call %s %s.ToggleReplayCamera"%(e2e.PLUGIN,g.mod(x.RUN)),"wait 0.6","tp %.2f %.2f %.2f 270"%(p[0]+0.9,p[1]+2.4,p[2]),"wait 0.7",*TK); v=[float(s.value(a).split()[0]) for a in q if a.cmd==UT+"time"]
show("pressed Take at",[round(a-v[0],1) for a in v[1:]],"s of game time after ESC"); r.shot("18-taken"); T1=there("taken"); g.run("wait 5"); there("5 s later"); show(lines54(m),errs(m)); keep(t1=T1,took=T0!=T1)
if T0!=T1: far(1)
