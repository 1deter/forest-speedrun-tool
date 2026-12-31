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
# step 6: WATCH from the surface, paused in the first second, on by 5 s
x.calm(r); g.run("wait 1"); show("in a cave before WATCH",d.in_cave(r)); m=r.mark(); s.show(r,"e2e-r40-dies"); s.view(r,"FirstPerson")
show(switches(m)); sh("s6-first"); T=float(st()["T"])
g.run("set %s._clock.T %.2f"%(RU,T+5),"set %s._camSnap true"%RU,"wait 0.5"); t0=time.time(); sh("s6-on5-at-once")
while x.get(r,"_lightBehind")=="True" and time.time()-t0<8: time.sleep(0.2)
time.sleep(1); sh("s6-on5"); time.sleep(3); sh("s6-on5-3s")
import json
t=json.loads((r.folder/"e2e-r40-dies.json").read_text())["at"]["cave-5"]["t"]
g.run(*s.stand(r,t)); time.sleep(1); sh("s6-at-run-picture"); show("run at",t,lum("run-cave-5"))
g.run(*s.stand(r,0.5)); g.run(TOG,"wait 2",TOG,"wait 0.5"); sh("s6-after-2s-play")
x.leave(r); r.unwind(); show([l for l in r.said(m).splitlines() if "Error" in l or "Exception" in l][:3])
