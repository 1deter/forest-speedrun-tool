# T-1970 4 (its steps 2 and 3 on GAMEPLAY and CONTROLS, paused), T-0700 7 paused, T-0996's slider by the pad's SetOption
#ddo=lambda: o4.of(r,"_dd.IsOpen"); cu=lambda: o4.of(r,"_dd._pick.Cursor")
def to(name,most=16):
    for _ in range(most):
        if nm_(lit_())==name: return True
        stp()
    show("not reached",name,nm_(lit_())); return False
o4.open_options(r,"gameplay")
show("pointer on VOICE COUNT",nm_(hov(690,718)),"step",nm_(stp()),"step",nm_(stp()),"moved to MUSIC",nm_(hov(560,615)),"step",nm_(stp()),"moved off",nm_(hov(1500,980)),"step",nm_(stp()))
to("Voice Count"); g.run("press Take","wait 0.5"); a=(ddo(),cu()); stp(); b0=cu(); stp(1); c=cu(); r.shot("b2-list"); g.run("press Back","wait 0.5"); show("A",a,"down",b0,"up",c,"B: list",ddo(),"Options",o4.is_open(r),"lit",nm_(lit_()),"value",rowsv().get("Voice Count"))
g.run("press Take","wait 0.5"); stp(); g.run("press Take","wait 0.8"); v1=rowsv()["Voice Count"]; show("A on the next one: list",ddo(),"value",v1)
i=o4.row(r,"Voice Count"); ch=o4.choices.__doc__; g.run("press Take","wait 0.5"); stp(1); g.run("press Take","wait 0.8"); show("picked back",rowsv()["Voice Count"],"list",ddo())
o4.open_options(r,"controls"); hov(1500,980); to("Crouch mode"); f=[rowsv()["Crouch mode"]]
for _ in range(2): g.run("press Take","wait 0.6"); f.append(rowsv()["Crouch mode"])
show("CROUCH by A",f,"lit",nm_(lit_())); g.run("press Back","wait 1.5"); show("B with no list: Options",o4.is_open(r),"panels",o4.panels(r))
o4.open_options(r,"gameplay"); hov(1500,980); to("slider5"); s0=slv(8)
for ax in ("SetOption","Horizontal"):
    for k in (1,-1): g.run("axis %s %d 0.2"%(ax,k),"wait 0.5"); show(ax,k,"MUSIC",slv(8)[5],"lit",nm_(lit_()))
r.shot("b2-slider"); show("start",s0,"now",slv(8))
