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
import math
cam=(448.57,79.16,109.55); seen=0
for K in ("MeshRenderer","LOD_Rocks","LOD_GroupToggle","LOD_Cave"):
    m=r.log.mark(); q=g.run("type %s 260 max=20000"%K,errors_ok=True)[0]; n=0
    ls=q.lines; show(K,len(ls),"lines", ls[-1][:120])
    for l in ls:
        p=s.PLACE.search(l)
        if not p: continue
        p=tuple(float(v) for v in p.groups()); fw=-(p[0]-cam[0]); rt=p[2]-cam[2]
        if fw<=1: continue
        a=(rt/fw/1.94+1)/2; v=(1-(p[1]-cam[1])/fw/1.0913)/2
        if 0.86<a<1.0 and 0.5<v<0.75 and n<40 and not re.search("Tree|Pine|Leaf|Bush|Grass|Flower|Birch",l): n+=1; show("  x=%.2f y=%.2f %.0f m"%(a,v,math.hypot(fw,rt)),l.strip()[:150])
