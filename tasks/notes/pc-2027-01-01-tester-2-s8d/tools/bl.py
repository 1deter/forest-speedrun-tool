BSID="e2e-s9-bend2"; x=r.shared("replays"); out=S.known(r,BSID); RC=S.runner(r)
q=((out or {}).get("bush") or [None])[0]; t1=out["at"]["bush-in"]["t"] if out else 0
def tog(): g.run("call %s._clock.TogglePause"%RC)
def clock(): return S.number(g.run("get %s._clock.T"%RC)[0])
def bend():
    """the bush's own bend: each numeric field of its touchBendingCollisionGS nearest him"""
    o=[h for h,a in S.nearest(r,"touchBendingCollisionGS",60) if e2e.dist(a,q)<2]
    return [re.sub(r"\s+"," "," ".join(g.run(*["get %s touchBendingCollisionGS.%s"%(h,f) for f in ("left","timer","easingControl")],errors_ok=True)[i].lines)).split("=")[-1].strip()[:12] for h in o[:1] for i in range(3)]
def own(n): g.run("tp %.2f %.2f %.2f 270"%(q[0]+6,q[1]+1.5,q[2]),*S.tilt(10),"wait 2.5"); r.shot(n); return len([1 for h,a in S.nearest(r,"BushDamage",12) if e2e.dist(a,q)<1])
