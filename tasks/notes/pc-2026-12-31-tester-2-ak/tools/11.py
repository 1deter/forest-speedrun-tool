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
W="#1659474"
b("fields %s LOD_GroupToggle"%W)
for i in range(4): b("fields %s LOD_GroupToggle._levels[%d]"%(W,i))
hs=["1755796","1717608","1662374","1677434","1722024"]; big={}
for h in hs: b("get #%s MeshRenderer.enabled"%h)
g.run(f31.at(f31.PLAIN) if 0 else "wait 0.1")
for tag,pick in (("body",hs[2:]),("rocks",hs[:2])):
    q=g.run(*["get #%s MeshRenderer.enabled"%h for h in pick]); was=[s.value(z) for z in q]
    g.run(*["set #%s MeshRenderer.enabled false"%h for h in pick]); g.run("wait 0.2"); r.shot("q2-off-"+tag)
    g.run(*["set #%s MeshRenderer.enabled %s"%(h,w.lower()) for h,w in zip(pick,was)]); show(tag,was)
r.shot("q2-on")
for K in ("touchBendingCollisionGS","touchBendingCollisionMultipleGS","touchBendingCollision"): b("type %s 5 max=8"%K)
