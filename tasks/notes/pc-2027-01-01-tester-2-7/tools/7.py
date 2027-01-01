# T-1355: finish, ONLINE, RESTART by a click; RESTART again in the wait; RESTART from play
step("05_clock_start","3c")
c5=r.shared("05_clock_start"); f=c5.first(r); t=r.context(); r.window(1920,1080); y=c5.on_place(r); here=(f.X,y+.1,f.Z); e2e.segments(t,f.spot("e2e-r5-click",*here))
def st(w): man,body,cam,sc=f.where(g); show(w,"camera, body, player from the spawn",[round(f.level(p,here),2) for p in (cam,body,man)],"time scale",sc,"holding",f.holding(g),"card",c5.up(f.card(g)))
f.finish(t,"e2e-r5-click"); g.run("tab practice","wait 0.3","set %s %s._page Online"%(e2e.PLUGIN,g.mod("practice")),"wait 0.5"); r.shot("on-before")
