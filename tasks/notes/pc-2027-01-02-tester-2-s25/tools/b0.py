show(FB,g.get("static:UnityEngine.Time","timeScale"),"ghosts",ghosts(),[l[:110] for l in g.run("find DryingRack 60",errors_ok=True)[0].lines][:5]); BB.clean(r); g.run("wait 1")
try: BB.must(r,"DryingRackLite",*FB)
except Exception as e: show(repr(e)[:200])
show("racks",BB.of(r,"DryingRack",*FB),"ghosts",ghosts(),[l[:110] for l in g.run("find DryingRack 60",errors_ok=True)[0].lines][:5]); g.run("tp %.1f 95 %.1f 270"%(FB[0]+5,FB[1]),*S.tilt(15),"wait 0.8"); r.shot("site"); small("site")
