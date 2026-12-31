import re
from PIL import Image, ImageStat, ImageChops
s=r.shared("side_by_side"); x=r.shared("replays"); d=r.shared("14_cave_doors"); RU=s.runner(r); TOG="call %s._clock.TogglePause"%RU
def lum(n): return [round(v,1) for v in ImageStat.Stat(Image.open(r.folder/(n+".png")).convert("RGB")).mean]
def diff(a,c): 
    i=[Image.open(r.folder/(n+".png")).convert("RGB") for n in (a,c)]; return [round(v,2) for v in ImageStat.Stat(ImageChops.difference(*i)).mean]
def st():
    q=g.run("get %s._clock.T"%RU,"get %s._lightBehind"%RU,"get static:UnityEngine.Time timeScale","get static:UnityEngine.Time time","get static:ForestOverlay.Game.WorldPace Silent",errors_ok=True)
    return dict(zip(("T","behind","scale","time","silent"),[s.value(y) or y.error for y in q]))
def sh(n):
    a=st(); r.shot(n); show(n,"RGB",lum(n),a); return a
def switches(m): return [l.split("] ",1)[-1][:120] for l in r.said(m).splitlines() if "cave switch at" in l or "Exception" in l or "[Error" in l]
f31=r.shared("31_far_things"); W="#1659474"; BODY="#1677434"; FAR="e2e-tai-far"
def wf():
    q=g.run("get %s MeshRenderer.enabled"%BODY,"get %s GameObject.activeInHierarchy"%BODY,"get %s LOD_GroupToggle._currentVisibility"%W,"get %s LOD_GroupToggle._nextVisibility"%W,"get %s LOD_GroupToggle.ShouldDoMainThreadRefresh"%W,"get static:UnityEngine.Time timeScale",errors_ok=True)
    return dict(zip(("rend","active","cur","next","todo","scale"),[s.value(z) or z.error for z in q]))
def follow(tag,secs,shots=(),every=0.4):
    t0=time.time(); last=None; left=list(shots)
    while time.time()-t0<secs:
        w=wf()
        if w!=last: show("  %s %.1f s"%(tag,time.time()-t0),w); last=w
        if left and time.time()-t0>=left[0]: r.shot("%s-%d"%(tag,left[0])); show("  picture",tag,left[0],"at %.1f s"%(time.time()-t0)); left.pop(0)
        time.sleep(every)
f31=r.shared("31_far_things"); T=s.known(r,FAR)["at"]["830-m"]["t"]
b("get static:PlayerCamLocation PlayerLoc","type WorkScheduler","members WorkScheduler Full")
q="\n".join(g.run("type WorkScheduler",errors_ok=True)[0].lines); WS=re.search(r"#-?\d+",q); 
P="%s WorkScheduler.ShouldDoFullCycle"%WS.group(0) if WS else "static:WorkScheduler ShouldDoFullCycle"
show(P); b("get "+P)
for i in range(3):
    if i:
        g.run(*s.stand(r,0.5)); g.run("wait 1.5"); w0=wf(); g.run(*s.stand(r,T)); g.run("wait 2"); show("back and there again",w0,wf())
    g.run(s.SPIKES); a=g.run("set %s true"%P,"get "+P,"wait 1",errors_ok=True); show([z.error or z.lines for z in a[:2]]); show("longest frame ms",f31.longest(r),wf()); r.shot("q3-full%d"%i)
b("get "+P)
