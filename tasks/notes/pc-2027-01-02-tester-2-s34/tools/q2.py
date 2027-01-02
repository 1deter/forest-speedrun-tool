# T-1970 4, paused, CONTROLS and DISPLAY: the pointer rests on a row, a step, the mouse moved; DISPLAY's list by A and B. Nothing is set
bef=None; cs=[]
def pic_(n): r.shot(n); cs.append(n)
for p_,pts in (("controls",((594,277),(558,487))),("display",((644,278),(558,434)))):
    o4.open_options(r,p_); v0=rowsv(),slv(12)
    for k,(px,py) in enumerate(pts):
        a=hov(px,py); pic_("%s%d-on"%(p_[0],k)); s1=stp(); pic_("%s%d-step"%(p_[0],k)); s2=stp(); hv=hov(px+6,py+1); pic_("%s%d-moved"%(p_[0],k)); off=hov(1500,980)
        show(p_,"rest on",nm_(a),"step",nm_(s1),"step",nm_(s2),"moved",nm_(hv),"off the rows",nm_(off))
    if p_=="display":
        to("Preset"); g.run("press Take","wait 0.5"); o_=ddo(); r.shot("d-list"); g.run("press Back","wait 0.5"); show("A: list",o_,"B: list",ddo(),"lit",nm_(lit_()),"Options open",o4.is_open(r)); pic_("d-back")
    show("values unchanged",(rowsv(),slv(12))==v0)
o4.shut(r); grid("q2",cs,box=(.02,.22,.42,.72),w=440,cols=4)
