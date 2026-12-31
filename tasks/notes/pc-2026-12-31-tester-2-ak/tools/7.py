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
y=x.calm(r); f=x.first(r); SID="e2e-tai-loads"
x.clock(r).make_state(r,SID,(f.X,y,f.Z),hands=True,narrow=True)
home=d.here(r)
for what,line in (("RESTART","restart "+SID),("Quick load","restore %s-src"%SID),("Full load","restore %s-src load"%SID)):
    g.run("release all","tp %.2f %.2f %.2f 90"%(f.X+15,y+0.5,f.Z+8),"wait 1"); away=d.here(r); m=r.mark(); t0=time.time()
    q=g.run(line,"wait 1.5",timeout=300)
    show(what,"away",round(e2e.dist(away,home),1),"m, after",round(e2e.dist(d.here(r),home),2),"m,",round(time.time()-t0,1),"s;",(q[0].error or " | ".join(q[0].lines))[:220])
    show("   warn/err:",[l[:200] for l in r.said(m).splitlines() if "[Error" in l or "Exception" in l or "[Warning" in l][:6]); r.shot("load-"+what.replace(" ","")); 
g.run("release all")
