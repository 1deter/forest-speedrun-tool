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
f31=r.shared("31_far_things"); T=s.known(r,FAR)["at"]["830-m"]["t"]; g.run(*s.stand(r,T)); F="%s LOD_GroupToggle._mpCheckAllPlayers"%W
r.undo("set %s true"%F); show("before",wf()); g.run("set %s false"%F); follow("q3flag",4,(),0.2); r.shot("q3-flag-off")
g.run("set %s true"%F); follow("q3back",4,(),0.2); r.shot("q3-flag-on"); b("get "+F)
x.leave(r); r.unwind(); b("get "+F); show(wf())
m=r.log.mark
show([l for l in open(str(e2e.LOG),encoding="utf-8",errors="replace").read().splitlines() if ("[Error" in l or "Exception" in l) and "SteamAPI" not in l and "Failed to unload" not in l])if hasattr(e2e.LOG,"__fspath__") or isinstance(e2e.LOG,str) else None
