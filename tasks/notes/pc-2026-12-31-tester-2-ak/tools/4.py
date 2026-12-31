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
g.run(*s.stand(r,9.91)); g.run("wait 2.5"); m=r.mark(); t0=time.time(); tr=[]
for i in range(1,11):
    g.run("set %s._clock.T %.2f"%(RU,9.91+i),"set %s._camSnap true"%RU)
    while time.time()-t0<i: time.sleep(0.02)
    q=st(); tr.append((q["T"],q["behind"],q["scale"]))
show("steps took",round(time.time()-t0,1),tr); show(switches(m))
sh("s5-at-end"); t0=time.time()
while x.get(r,"_lightBehind")=="True" and time.time()-t0<8: time.sleep(0.2)
show("light behind for another",round(time.time()-t0,1)); sh("s5-end"); show("run-inside",lum("run-inside"),"run-inside-later",lum("run-inside-later"))
x.leave(r); r.unwind(); b("get static:UnityEngine.Time timeScale")
