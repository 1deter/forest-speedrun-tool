# T-1588 4: a dock standing in the lake by the shore, walked past at full pace, the building recorder on and off by turns
r.step="5c-6"; BB.clean(r); FT="static:ForestOverlay.Game.FrameTimer"; U="static:UnityEngine.Time"; RT="set "+e2e.PLUGIN+" "+r.g.mod("practicerun")+"._timer._recordBuildings "
def dock(r,out):
    g.run("tp 680 43 -412 0","wait 2"); was={q[1:] for q in ghosts()}
    a=g.run(BB.probe("Make","Dock"),"wait 0.5",BB.probe("Aim",680,-400,4),"wait 0.2",BB.probe("Place"),"wait 0.5",errors_ok=True,timeout=60); new=[q for q in ghosts() if q[1:] not in was]; show([(BB.said(q) or "")[:90] for q in a if q.cmd.startswith("call")],new)
    if new: show(BB.said(g.run(BB.probe("Build",new[0][2],new[0][3],4),"wait 2",errors_ok=True,timeout=60)[0])[:160]); S.moment(r,out,"dock")
def walks(r,out):
    val=lambda b_: float(e2e.parse_value(b_.lines[0]).split()[0].replace(",","")); res={True:[],False:[]}; was=g.get(FT,"SpikeMs")
    try:
        g.run("set %s SpikeMs 20"%FT,RT+"true","tp 660 43 -412 80","wait 3")
        for k in range(8):
            on=k%4 in (0,3)
            b_=g.run(RT+("true" if on else "false"),"tp 660 43 -412 80","wait 1.5","call %s Spikes"%FT,"get %s frameCount"%U,"get %s realtimeSinceStartup"%U,"key LeftShift down" if 0 else "wait 0","axis Vertical 1 5","wait 5","get %s frameCount"%U,"get %s realtimeSinceStartup"%U,"call %s Spikes"%FT,"get player Transform.position","release all",errors_ok=True,timeout=60)
            v=[val(q) for q in b_ if q.cmd.startswith("get %s"%U)]; sp=BB.said([q for q in b_ if q.cmd.endswith(" Spikes")][-1]); at_=[q.lines[0][-30:] for q in b_ if q.cmd.startswith("get player")]
            res[on].append(1000*(v[3]-v[1])/(v[2]-v[0])); show("on " if on else "off","%.3f ms a frame"%res[on][-1],sp[:260],at_)
    finally: g.run(RT+"true","set %s SpikeMs %s"%(FT,was),"release all",errors_ok=True)
    show("mean on %.3f off %.3f"%(sum(res[True])/4,sum(res[False])/4),BB.said(g.run("call static:ForestOverlay.Game.SceneWatch Spent")[0])[:200])
out=S.film(r,"e2e-5c-dock",[(1.5,dock,None),(0,walks,None),(0,("wait 0.5",),"end")],state={"hands":True}); show("clock at the end",out["at"]["end"]["t"])
