# T-1355: RESTART by a click in the wait, and from play 8 m away (ONLINE has no spot here, so no button)
c5=r.shared("05_clock_start"); f=c5.first(r); t=r.context(); here=c5.spawn_of(r,f) if 0 else None
y=c5.on_place(r); here=(f.X,y+.1,f.Z); e2e.segments(t,f.spot("e2e-r5-click",*here))
def st(w): man,body,cam,sc=f.where(g); show(w,"camera, body, player from the spawn",[round(f.level(p,here),2) for p in (cam,body,man)],"scale",sc,"waits",f.holding(g),"card",c5.up(f.card(g))); r.shot("st-"+w)
def click(w):
    g.run("tab practice","wait 0.3","set %s %s._page Local"%(e2e.PLUGIN,g.mod("practice")),"wait 0.4"); r.shot("b-"+w); r.real("click",0,1766,1022); time.sleep(1.2); st(w)
f.finish(t,"e2e-r5-click"); click("finished"); click("wait")
f.move(g); g.run("tp %.1f %.2f %.1f 90"%(f.X-8,y+.3,f.Z),"wait 1"); click("play"); f.move(g)
