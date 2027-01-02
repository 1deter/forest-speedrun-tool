# how often each animal call starts as the replay plays over it, and after a jump past it
SP="static:ForestOverlay.Game.SoundProbe Paths."
def kinds():
    n=int(float(S.value(g.run("get "+SP+"Count")[0]))); q=g.run(*[l for i in range(n+4) for l in ("get %skeySlots[%d]"%(SP,i),"get %svalueSlots[%d].Count"%(SP,i),"get %svalueSlots[%d].Last"%(SP,i))],errors_ok=True)
    return [[("?" if v.error else S.value(v))[-60:] for v in q[i:i+3]] for i in range(0,len(q),3) if "fauna/ambient_creatures" in " ".join(q[i].lines)]
mk=S.show(r,"t1226-life"); RC=S.runner(r); S.view(r,"FirstPerson")
def play(tag,t0,sec):
    g.run(*S.stand(r,t0)); g.run("wait 1",PR%"Begin","call %s._clock.TogglePause"%RC,"wait %.1f"%sec); tt=x.get(r,"_clock.T"); S.hold(r); show(tag,t0,"to",tt,kinds()); g.run(PR%"End")
play("over the two deer calls",0.5,4); play("after a jump past them",5.0,5); play("back, over them again",1.0,3); play("over the end's boar",26.5,3)
x.leave(r); g.run("wait 1"); show(errs(mk))
