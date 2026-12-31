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
f31=r.shared("31_far_things"); x.calm(r); g.run("set static:TheForestAtmosphere Instance.TimeOfDay 30")
g.run(f31.at(f31.MEADOW),"wait 5"); 
g.run(f31.at(f31.PLAIN)); t0=time.time()
for w in (1,2,5,10):
    while time.time()-t0<w: time.sleep(0.02)
    a=time.time()-t0; r.shot("b1-%d"%w); show(w,"asked at",round(a,2))
b("get camera Transform.position","get camera Transform.eulerAngles","get camera Camera.fieldOfView","help")
b("type LOD_GroupToggle 60 max=40")
