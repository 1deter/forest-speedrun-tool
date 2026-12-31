f=x.first(r); y=x.calm(r); T=s.known(r,"e2e-tam-cave")["at"]["inside-later"]["t"]
def live(): return dict(zip(("day","scale","cave","fog","ambient"),vals("get %s Instance.TimeOfDay"%ATM,"get static:UnityEngine.Time timeScale","get static:TheForest.Utils.LocalPlayer IsInCaves","get static:UnityEngine.RenderSettings fogDensity","get static:UnityEngine.RenderSettings ambientIntensity")))
for how in ("ESC","Quick load"):
    n=how.split()[0].lower(); g.run("set %s Instance.TimeOfDay 30"%ATM,"restore e2e-tam-cstate-src","wait 3",timeout=120)
    show(how,"live before",live(),d.here(r)); r.shot("c-%s-0before"%n); show("  RGB",lum("c-%s-0before"%n))
    m=r.mark(); s.show(r,"e2e-tam-cave"); s.view(r,"FirstPerson"); g.run(*s.stand(r,1.5)); g.run("wait 1")
    end=("call %s %s.ToggleReplayCamera"%(e2e.PLUGIN,g.mod(x.RUN))) if how=="ESC" else "restore e2e-tam-cstate-src"
    q=g.run("set %s._clock.T %.4f"%(RU,T),"set %s._camSnap true"%RU,"wait 1.5","get %s._lightBehind"%RU,"get %s._clock.Paused"%RU,end,timeout=120)
    show("  1.5 s after the jump: light behind",s.value(q[3]),"paused",s.value(q[4]),"end",q[5].error or q[5].lines[:1]); t0=time.time()
    for k in (0.5,3,8):
        time.sleep(max(0,k-(time.time()-t0))); p="c-%s-%s"%(n,str(k).replace(".","_")); r.shot(p); show("  +%.1f s"%(time.time()-t0),"RGB",lum(p),live(),"replay on",x.on(r))
    show("  back at",d.here(r),"walks",x.free(r)); show("  log",[l.split("] ",1)[-1][:110] for l in r.said(m).splitlines() if "cave switch" in l],errs(m))
r.unwind()
