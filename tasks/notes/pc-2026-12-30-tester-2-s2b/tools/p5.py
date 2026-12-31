s=r.shared("side_by_side"); bl=r.shared("buildings"); f=r.load("08_first_move")
r.option("views.thisrun.keepdone","on"); r.option("views.thisrun.live","on")
ROPE="Cave10RopeSection/ropeTriggerTop"
def stairs(r,out):
    g.run("tp %.1f %.1f %.1f 0"%(PL[0],f.Y+0.2,PL[1]-5),"wait 1")
    out["st0"]=g.get("player","Transform.position")
    g.run("axis Vertical 1 3","wait 3.2"); out["st1"]=g.get("player","Transform.position"); s.moment(r,out,"stairs-top")
def rope(r,out):
    g.run("tp 489 57.5 -86","wait 2"); h=re.search(r"#-?\d+","\n".join(g.run("find PlayerClimbRopeAction",errors_ok=True)[0].lines))
    out["ropecall"]=[(x.cmd,x.error,x.lines[:2]) for x in g.run("find ropeTriggerTop 40","type activateClimbTop 60",errors_ok=True)]
    t=re.search(r"(#-?\d+)[^\n]*",out["ropecall"][1][2][0] if out["ropecall"][1][2] else "")
    if h and t:
        out["enter"]=[(x.cmd,x.error,x.lines[:2]) for x in g.run("call %s PlayerClimbRopeAction.enterClimbRopeTop %s"%(h.group(0),t.group(1)),"wait 3.5",errors_ok=True)]
        out["on"]=g.get(ME,"AnimControl.onRope"); s.moment(r,out,"rope-high")
        g.run("axis Vertical -1 4","wait 4.2"); s.moment(r,out,"rope-low")
def swim(r,out):
    g.run("tp 330 45 1405 0","wait 4"); out["w0"]=(g.get("player","Transform.position"),g.get(ME,"FpCharacter.swimming"))
    g.run("axis Vertical 1 3","wait 3.2"); out["w1"]=(g.get("player","Transform.position"),g.get(ME,"FpCharacter.swimming")); s.moment(r,out,"swim-end")
PL=(618.0,-711.0)
def prep(r):
    show("stairs built:", bl.put(r,"Stairs",PL[0],PL[1],back=8)); pic("stairs-there")
    return ["tp %.2f %.2f %.2f 270"%(f.X,f.Y+0.2,f.Z),"wait 1"]
out=s.film(r,"e2e-r19-feet",[(1.5,stairs,None),(0,rope,None),(0,swim,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":prep})
for k,v in out.items():
    if k not in("traces",): show(k,v)
