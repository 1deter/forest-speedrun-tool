g.run("tp 971 64.5 -599.6 270","wait 2.5"); h,p,root=case4(); q=d.here(r); show("case",h,p,root,"I",q)
g.run("axis Vertical 0.6 %.2f"%max(0.1,(q[0]-p[0]-2.2)/4),"wait 1.5","release all",*s.tilt(42)); g.run("wait 0.6"); h,p,root=case4(); show("near",p,d.here(r)); r.shot("8-shut")
g.run("call %s SuitCase.Open_Perform"%h,"wait 1.8"); keep(p4r=root); mine("opened"); r.shot("8-open")
for l in g.run("inspect %s"%root)[0].lines[:45]: show("  ",l.strip()[:130])
