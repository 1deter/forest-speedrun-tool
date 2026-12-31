t0=time.time()
kindof=lambda: r.g.get(e2e.PLUGIN,r.g.mod("practice")+"._selected.Checkpoints[2].Kind")
def rep():
    if p.field(r,"_confirm.Open")=="True":
        fr=m.take(r,"rep",1); at=ctr(fr,"REPLACE"); clk2(at,0.8)
fr=m.take(r,"rep0",1); show([n[0] for n in names(fr) if 480<n[1][1]<640 and n[1][0]<1330 and n[1][0]>600]); rep()
show("kind",kindof(),"list",any_())
fr=m.take(r,"k4",1); show([n for n in names(fr) if n[1][0]>1180 and 500<n[1][1]<640]); pic("item-set")
at=ctr(fr,"Item",0,1200) if len([1 for n in names(fr) if n[0]=="Item"]) else None
show(at)
if any_()=="True": r.real("key",0.2,"01",0.06); r.g.run("wait 0.4")
rowy=[n for n in names(fr) if n[0] in("Item","Pick up","Has")]
if at: gen("cpitem",at,["1e","2d"])
show("s",round(time.time()-t0))
