# E at the rope, looking lower; else the prompt given by the bridge (GrabEnter), the E real; then up, down
def take_():
    for ti in (30,45,60):
        at_c(0,-.8,0,ti); g.run("press Take 3","wait .7",errors_ok=True); s_=ln("get %s CraneTrigger._state"%c)[0]
        if "Idle" not in s_: return "by itself, looking %d down"%ti
    at_c(0,-.8,0,0); g.run("call %s CraneTrigger.GrabEnter"%c,"wait .1",errors_ok=True); g.run("press Take 3","wait .7",errors_ok=True); return "after GrabEnter"
def cs(t):
    q=ln(*["get %s CraneTrigger.%s"%(c,f) for f in ("_state","_floor.enabled","_platformTr.position.y")]); show(t,"he",me(),[v.split("=",1)[-1].strip()[:16] for v in q])
show(take_()); cs("E"); r.shot("g4-0"); g.run("axis Vertical 1 4","wait 2"); r.shot("g4-1"); g.run("wait 2.1"); cs("W 4 s"); r.shot("g4-2"); g.run("axis Vertical -1 2","wait 2.1"); cs("S 2 s"); r.shot("g4-3"); sheet4("g4",["g4-%d"%i for i in range(4)])
