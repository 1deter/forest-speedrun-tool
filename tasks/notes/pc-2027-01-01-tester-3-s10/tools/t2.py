# T-1101 again: the box's own BACK (the first of the two), then the yes
w17.online(r,w17.MINE); g.run("wait 2.5"); w17.pick(r,w17.MINE); clk("d1","DELETE ONLINE"); show("box",p.box(r))
clk("d2","BACK",last=False); show("after BACK: box",p.box(r),"online",onl()); words("d2w")
clk("d3","DELETE ONLINE"); show("box",p.box(r)); mk=r.mark(); clk("d4","DELETE",last=True)
r.until("answer",lambda:"Delete: '" in r.said(mk),40); g.run("wait 1.5"); show([l[22:200] for l in r.said(mk).splitlines()][-4:],"online",onl(),"here",xf.in_list(r,w17.MINE)); words("gone"); r.shot("d5"); show("errs",errs(mk))
