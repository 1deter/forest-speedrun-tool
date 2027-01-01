# step 9 on: what SAVE HERE did; on the spot with three times CLEAR TIMES, SAVE HERE over a start, then the copy's DELETE
mk=r.mark(); show([l[22:170] for l in r.said(0).splitlines() if re.search(r"tart saved|savestate|capture|Saved",l,re.I) and "Bridge" not in l][-4:])
six=r.shared("06_timer"); p.show(r,six.FIVE,p.EDIT); clk("m1","SAVE HERE"); show("box over a start",p.box(r))
if p.box(r)!="none": clk("m2","BACK",last=False); show("box",p.box(r))
p.show(r,six.FIVE); words("m3w"); i=find("m3","CLEAR TIMES")
if i: clk("m4","CLEAR TIMES"); show("box",p.box(r)); clk("m5","CLEAR" if find("m5x","CLEAR") else "DELETE"); g.run("wait 0.6"); words("m6"); r.shot("m6")
c_="s-830439794bad"; p.show(r,c_,p.EDIT); clk("n1","DELETE"); show("box",p.box(r)); clk("n2","BACK",last=False); show("here",xf.in_list(r,c_)); clk("n3","DELETE"); show("box",p.box(r)); clk("n4","DELETE"); g.run("wait 0.6"); show("here",xf.in_list(r,c_)); r.shot("n5"); show("errs",errs(mk))
