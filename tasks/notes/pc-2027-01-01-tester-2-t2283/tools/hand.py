import collections
def lit(at_,yaw,pitch):
    def go(r,out):
        g.run("tp %.2f %.2f %.2f %d"%(at_[0],y+0.2,at_[1],yaw),*S.tilt(pitch)); g.run(S.add(71,2),S.equip(71),"wait 2")
        for k in range(4):
            g.run("hold Lighter 1.5","wait 2.2"); h=S.nearest(r,"LightableItemController",5)
            v=[S.value(a) for a in g.run("get %s LightableItemController.isLit"%h[0][0],"get %s LightableItemController.fire.activeSelf"%h[0][0],errors_ok=True)] if h else None
            if v==["True","True"]: break
        out.setdefault("lit",[]).append((k+1,v))
    return go
def fires(): return re.findall(r"(#-?\d+)\s+(?:Pooling/Pool_Particles/)?Fire\(Clone\)\d*\s","\n".join(g.run("find Fire(Clone)",errors_ok=True)[0].lines))
def ps(h,*more):
    q=g.run(*["get %s ParticleSystem.%s"%(h,f) for f in ("particleCount","time","isPaused")+more],errors_ok=True)
    return [(a.error or " ".join(a.lines)).split("=")[-1].strip()[:40] for a in q]
def rep(tag,t=None,pic=True):
    if t is not None: g.run(*S.stand(r,t))
    f=fires(); show(tag,"at",S.value(g.run("get %s._clock.T"%S.runner(r))[0]),"fires",len(f),[ps(h) for h in f[:4]])
    if pic: r.shot("rep-"+tag)
def flames(sid): return [l[:130] for l in raw(sid) if l.startswith(("flame","burn","gone")) or "flame|" in l][:30]
