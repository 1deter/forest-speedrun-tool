t0=time.time(); sid="e2e-s10-throw10b"; out=S.known(r,sid); S.show(r,sid); S.view(r,"FirstPerson"); RC=S.runner(r)
def ps(tag):
    h=re.findall(r"(#-?\d+)\s+(Fire\(Clone\)\S*)","\n".join(g.run("find Fire(Clone)",errors_ok=True)[0].lines))
    show(tag,g.get(*("%s._clock.T"%RC).split(" ",1)) if 0 else "",h[:4])
    for a,n in h[:3]: show("  ",n,[(q.error or " ".join(q.lines))[-60:] for q in g.run("get %s ParticleSystem.particleCount"%a,"get %s ParticleSystem.isPlaying"%a,"get %s ParticleSystem.isPaused"%a,"get %s ParticleSystem.time"%a,errors_ok=True)])
g.run(*S.stand(r,19.06)); ps("jumped"); r.shot("jump-19")
g.run(*S.stand(r,13.5)); g.run("call %s._clock.TogglePause"%RC,"wait 2.5"); r.shot("play-a"); ps("playing"); g.run("wait 1.5"); r.shot("play-b"); S.hold(r); r.shot("play-held"); ps("held"); show("T",[S.value(a) for a in g.run("get %s._clock.T"%RC)])
g.run("wait 1.5"); r.shot("play-held2"); x.leave(r); show(round(time.time()-t0))
# the bottle by hand, no run
t0=time.time(); g.run("tp %.2f %.2f %.2f 300"%(F.X+2,x.calm(r)+0.2,F.Z-2),*S.tilt(-3)); g.run(S.add(71,2),S.equip(71),"wait 2.5")
for i in range(2):
    g.run("press Lighter"); 
    for k in range(3): g.run("wait 0.7"); r.shot("lit-%d%d"%(i,k))
show([l.strip()[:130] for l in g.run("find olotov",errors_ok=True)[0].lines if "ight" in l][:8]); show(round(time.time()-t0))
