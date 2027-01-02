# up 2.4 s, ridden down, RESTART while it goes down and once standing still; free, walks, crane usable again
def fc():
    global c,p_
    c=min(S.nearest(r,"CraneTrigger",90),key=lambda q:math.hypot(q[1][0]-635.5,q[1][2]+702.45))[0]; p_=[float(v) for v in S.PLACE.search(ln("get %s CraneTrigger.transform.position"%c)[0]).groups()]
def onc(): fc(); at_c(0,-.8,0,30); g.run("press Take 3","wait .7")
def ride(tag,down,*ld):
    onc(); cs(tag+" E"); g.run("axis Vertical 1 2.4","wait 2.5"); cs(tag+" up"); g.run("axis Vertical -1 %g"%down,"wait %g"%min(down,1)); cs(tag+" down"); r.shot("g5-"+tag+"0"); mk=r.mark(); g.run(*ld,"wait 1",timeout=100); fc(); cs(tag+" LOADED"); fr_("  he"); r.shot("g5-"+tag+"1"); walk(); show([l[21:200] for l in r.said(mk).splitlines() if "crane" in l.lower()][:3],errs(mk))
g.run("restart e2e-s32-cr","wait 1.5",timeout=100); fc(); cs("fresh")
ride("a",3,"restart e2e-s32-cr"); ride("b",1,"restart e2e-s32-cr")
onc(); cs("used again"); g.run("axis Vertical 1 1","wait 1.1"); cs("rides"); g.run("press Take 3","wait .7"); cs("let go by E"); sheet4("g5",["g5-a0","g5-a1","g5-b0","g5-b1"])
