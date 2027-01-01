# L1 stands still?, L2: jump to 6.1 s and play on; L3: jump to 8.5 s, back before the light, played through; the jump to 1.7 s
t0=time.time(); sid="e2e-t2283-m"; mk=S.show(r,sid); S.view(r,"FirstPerson"); RC=S.runner(r); L0=10.744
def play(sec,tag):
    """one batch a reading: the clock and the count of the same moment"""
    o=[]; end=time.time()+sec; g.run("call %s._clock.TogglePause"%RC)
    while time.time()<end:
        f=fires(); q=g.run("get %s._clock.T"%RC,*(a for h in f[:2] for a in ("get %s ParticleSystem.particleCount"%h,"get %s ParticleSystem.time"%h)),"wait 0.05",errors_ok=True)
        o.append((round(S.number(q[0])-L0,2),f[:2],[(a.error or S.value(a))[:6] for a in q[1:-1]]))
    S.hold(r); show(tag,*["\n  %s"%(v,) for v in o])
g.run(*S.stand(r,L0-1)); rep("s61",L0+6.1); g.run("wait 1.5"); rep("s61-later")
play(5,"L2 on from 6.1")
g.run(*S.stand(r,L0-1)); rep("s85",L0+8.5,False); g.run(*S.stand(r,L0-0.5)); play(9,"L3 from before the light")
g.run(*S.stand(r,L0-1)); rep("s17",L0+1.7)
show("errs",errs(mk),round(time.time()-t0))
