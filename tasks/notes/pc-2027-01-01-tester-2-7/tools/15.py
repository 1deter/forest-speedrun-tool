# T-1340 3: an old spot with a start zone 6 m west of the spawn; then the spot made here is deleted on its page
c5=r.shared("05_clock_start"); f=c5.first(r); y=c5.on_place(r); EL="get "+f.path(g,"_timer.Run.Recorder.Elapsed"); TM="get "+f.path(g,"_timer.Status")
e2e.segments(r.context(),f.spot("e2e-7-old",f.X,y+.1,f.Z,start="zone %.2f %.2f %.2f 2"%(f.X-6,y,f.Z))); g.run("tab close","restart e2e-7-old","wait 1",timeout=100)
def st(w): show(w,f.where(g)[0],[b.lines[0][-60:] for b in g.run(TM,EL)],"waits",f.holding(g))
st("at the spawn"); r.real("key",0,"11",0.3); g.run("wait 0.4"); st("walked a little, outside"); r.shot("old1"); r.real("key",0,"11",1.0); g.run("wait 0.3"); st("walked into it"); r.shot("old2")
g.run("tab practice","wait 0.4","set %s %s._page Local"%(e2e.PLUGIN,g.mod("practice")),"wait 0.5"); clk("pick","spot 06:47:31",last=False); clk("del","DELETE"); r.shot("del2")
