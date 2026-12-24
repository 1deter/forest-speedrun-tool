from b import *
PR=M%"practice"; p=pos(); shut()
R(["uploads on"]); R(["tab practice","call "+PR+".ShowPage 1","wait 2"]); sh("l1"); R(["call "+PR+".ShowPage 0"]); tab()
B("sendspot zz state","l2",twice=True); B("edit zz state","l3",after=1); tab()
B("deleteonline ",mid="l4",enter=False); shut(); B("deleteonline zz state","l5",after=.1); R([CL+".Enter false","wait 3"]); sh("l6"); print([l for l in R(["spots zz state"]).splitlines() if "'" in l]); B("edit zz state","l7"); tab()
R(["uploads restore"])
B("set feature online off"); 
for c in ("downloadspot","sendspot","removespot","deleteonline"): B(c,mid="m"+c[:2],enter=False); shut()
B("set feature online on")
said(p,r"ommand line: (ran|not)|xception|ebsite|pload"); sheet("B",c=3,w=640)
