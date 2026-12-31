t0=time.time()
p.show(r,w17.MINE,p.EDIT)
grp=lambda: p.field(r,"_selected.Category")
trial("group","practice","_groupDd",lambda f:c.mark(f,"Group"),grp,["31"])
def lst(f,fresh=""): return [t for t in names(f) if t[1][0]>1100 or t[1][0]>600]
clk2(c.mark(m.take(r,"cp0",1),"+ Checkpoint"),0.8)
fr=m.take(r,"cp1",1); pic("cp1"); show([n for n in names(fr) if n[1][0]>1180])
show("s",round(time.time()-t0))
