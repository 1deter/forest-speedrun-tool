# T-1226 step 7, the replay: the watcher at the start, own enemies on; played through the 18 s at the far place
def sounds(tag):
    q=g.run(PR%"Report","get static:ForestOverlay.Game.SoundProbe Paths",errors_ok=True); n=" ".join(q[0].lines)[:70]; k=re.findall(r'\["(event:[^"]+)"\]'," ".join(q[1].lines)); z="static:ForestOverlay.Game.SoundProbe Paths[%s]."
    c=g.run(*["get "+z%p_+f for p_ in k for f in ("Count","Last")],errors_ok=True) if k else []
    o={p_:[c[2*i].error or S.value(c[2*i]),c[2*i+1].error or S.value(c[2*i+1])] for i,p_ in enumerate(k)}; show(tag,n,o); return o
def acts():
    """the replay's own copies that are on: kind and place"""
    return [l.strip()[l.find("ForestOverlay_Actor"):][:95] for l in g.run("find ForestOverlay_Actor 5000",errors_ok=True)[0].lines if "[inactive]" not in l and "Actor" in l]
g.run("set static:Cheats NoEnemies false","set static:Cheats GodMode true","wait 1",PR%"Begin","wait 8"); sb_=sounds("BEFORE, 8 s at his place"); g.run(PR%"End")
mk=S.show(r,"t1226-life"); RC=S.runner(r); S.view(r,"FirstPerson"); g.run("set static:Cheats NoEnemies false",*S.stand(r,o7["at"]["y0"]["t"]-1))
g.run("wait 3",PR%"Begin","call %s._clock.TogglePause"%RC); z=time.time()
while time.time()-z<18 and float(S.number(g.run("get %s._clock.T"%RC)[0]))<o7["at"]["y270"]["t"]+.5:
    t_=x.get(r,"_clock.T"); show("T",t_,"own near",near(PL),"held",g.get("static:ForestOverlay.Game.ReplayAnimals","Count"),"copies",acts()); g.run("wait 1.5")
S.hold(r); sr=sounds("REPLAY"); g.run(PR%"End")
S.beside(r,o7,["y0","y90","y180","y270"],"no animal or cannibal that was not in the run",crop=None)
g.run(PR%"Begin"); x.leave(r); g.run("wait 2"); sounds("AFTER ESC, about 2 s"); near_=near((649,96,-693)); g.run("wait 6"); sounds("AFTER ESC, 8 s"); g.run(PR%"End"); show("near him",near_,errs(mk),x.ending(r,mk)[-2:])
