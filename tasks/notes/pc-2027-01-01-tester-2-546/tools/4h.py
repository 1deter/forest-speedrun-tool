# ESC at the camp, take and capture within 3 s, on the log's own clock
go(); zone="Coins (1)"; a=R("as found"); i=first1(zone,a); ok=False
for back,tilt in ((1.3,62),(1.6,55),(1.0,70)):
    p=e2e.parse_vec(one_there(zone,i)[1]); g.run("tp %.2f %.2f %.2f 270"%(p[0]+back,p[1]+2.4,p[2]),"wait 1",*s.tilt(tilt)); x.watch(r,"e2e-t546-n"); g.run("wait 1.5"); m=r.mark()
    q=g.run("call %s %s.ToggleReplayCamera"%(e2e.PLUGIN,g.mod(x.RUN)),UT+"realtimeSinceStartup","wait 1","press Take","wait 0.6",UT+"realtimeSinceStartup","capture t546-e","wait 5",timeout=120,errors_ok=True)
    f=[float(s.value(c).split()[0]) for c in q if c.cmd.startswith("get")]; b1=R("5 s after the capture"); show("replay on",x.on(r),"ESC to capture %.1f s"%(f[1]-f[0]),"taken:",b1[zone][i]=="0")
    if b1[zone][i]=="0": break
w=dict(a); w[zone]=a[zone][:i]+"0"+a[zone][i+1:]; cmp(w,b1,"step 4, ESC, take, capture"); show(cz(m),errs(m))
