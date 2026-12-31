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
# step 2: paused on the surface, one jump to 10 s after the entry (11.91)
g.run(*s.stand(r,8.0)); g.run("wait 2"); sh("s2-surface")
m=r.mark(); g.run("set %s._clock.T 21.91"%RU,"set %s._camSnap true"%RU); t0=time.time(); left=None; quiet=[]; clk=[]
while time.time()-t0<9:
    q=st(); clk.append((round(time.time()-t0,1),q["behind"],q["scale"],q["time"])); quiet.append(q["silent"])
    if q["behind"]=="False" and float(q["scale"])==0 and time.time()-t0>2: break
    time.sleep(0.25)
show("trace",clk[:2],clk[-3:]); show("silent all the while",set(quiet),len(quiet)); show(switches(m))
sh("s2-a"); time.sleep(3); sh("s2-b"); show("two pictures 3 s apart, mean difference",diff("s2-a","s2-b"))
# step 3: back to the surface
m=r.mark(); g.run("set %s._clock.T 8.0"%RU,"set %s._camSnap true"%RU); t0=time.time(); clk=[]
while time.time()-t0<4:
    q=st(); clk.append((round(time.time()-t0,1),q["scale"]));
    if float(q["scale"])==0 and time.time()-t0>0.5: break
    time.sleep(0.1)
show("stands after",clk[-1],switches(m)); sh("s3-a"); time.sleep(3); sh("s3-b"); show("diff",diff("s3-a","s3-b"),"to the surface before",diff("s2-surface","s3-b"))
