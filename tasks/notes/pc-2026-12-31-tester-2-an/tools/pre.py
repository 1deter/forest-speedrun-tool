import re, json, math
from PIL import Image, ImageStat, ImageChops
s=r.shared("side_by_side"); x=r.shared("replays"); d=r.shared("14_cave_doors"); RU=s.runner(r); TOG="call %s._clock.TogglePause"%RU
CASE=(728,607); FLARE=(747,622); KEEP=r.folder/"an.json"; UT="get static:UnityEngine.Time "
def lum(n): return [round(v,1) for v in ImageStat.Stat(Image.open(r.folder/(n+".png")).convert("RGB")).mean]
def diff(a,c): return [round(v,2) for v in ImageStat.Stat(ImageChops.difference(*[Image.open(r.folder/(n+".png")).convert("RGB") for n in (a,c)])).mean]
def errs(m): return [l[:230] for l in r.said(m).splitlines() if ("[Error" in l or "Exception" in l or "[Warning" in l) and "SteamAPI" not in l]
def vals(*l): return [s.value(q) if not q.error else "ERR "+q.error[:80] for q in g.run(*l,errors_ok=True)]
def keep(**k):
    o=json.loads(KEEP.read_text()) if KEEP.exists() else {}; o.update(k); KEEP.write_text(json.dumps(o)); return o
def zone(h): return vals("get %s GreebleZone.currentlyVisible"%h,"get %s GreebleZone.MpSync"%h)
def zones(): return {n:zone(keep()[n]) for n in ("case","flare")}
def st(): return dict(zip(("T","behind","scale","time","silent","paused"),vals("get %s._clock.T"%RU,"get %s._lightBehind"%RU,UT+"timeScale",UT+"time","get static:ForestOverlay.Game.WorldPace Silent","get %s._clock.Paused"%RU)))
def jump(t): return ("set %s._clock.T %.4f"%(RU,t),"set %s._camSnap true"%RU)
def world(secs,every=0.1):
    """Game time given to a paused replay from now on: [(real s, timeScale, game time)] -> total and when it last ran."""
    n=int(secs/every); q=g.run(*([UT+"realtimeSinceStartup",UT+"timeScale",UT+"time","wait %.2f"%every]*n),timeout=secs*4+60); q=[s.value(a) for a in q if a.cmd.startswith("get")]
    f=lambda v: float(v.split()[0]); rows=[tuple(map(f,q[i:i+3])) for i in range(0,len(q),3)]; last=[a[0] for a in rows if a[1]>0]
    return "game time given %.2f s, last ran at %.2f s of %.2f watched"%(rows[-1][2]-rows[0][2],(last[-1]-rows[0][0]) if last else 0,rows[-1][0]-rows[0][0])
def inst(h,most=10):
    n=int(vals("get %s GreebleZone.InstanceCount"%h)[0] or 0); out=[]
    for i in range(min(n,most)):
        a=vals("get %s GreebleZone.instances[%d]"%(h,i),"get %s GreebleZone.instances[%d].transform.position"%(h,i),"get %s GreebleZone.InstanceData[%d].Destroyed"%(h,i)); out.append(a)
    return n,out
BZ=(1048.4,57.11,521.65)
def closed(metres=60): return s.nearest(r,"SuitCase",metres)
def look_at(p,back,pitch): g.run("tp %.2f %.2f %.2f 270"%(p[0]+back,p[1]+1.5,p[2]),"wait 1.2",*s.tilt(pitch)); g.run("wait 0.4")
def parts(root):
    q=g.run("inspect %s"%root,errors_ok=True)[0]; return {w:("inactive" not in l) for l in q.lines for w in ("trigger","Interior","LidAnim") if " %s "%w in l or l.strip().endswith(" "+w)},[re.search(r"parent (#-?\d+)",l).group(1) for l in q.lines if "parent #" in l]
YB=(1048.9,49.11,519.05)
def fresh():
    q=g.run("restore e2e-tan-s0 load","wait 3",timeout=200); show("full load of s0:",(q[0].error or " | ".join(q[0].lines))[:120],d.here(r)); refind()
def refind():
    q=g.run("type GreebleZone all max=6000",timeout=120)[0]; o={}
    for l in q.lines:
        h=re.match(r"\s*(#-?\d+)",l); p=s.PLACE.search(l)
        if not (h and p): continue
        p=tuple(float(v) for v in p.groups())
        for n,a,w in (("case",(728.11,607.38),"SuitcaseReal"),("flare",(746.86,622.22),"FlareCase"),("b",(1048.4,521.65),"SuitcaseReal"),("c",(955.47,-607.48),"SuitcaseReal")):
            if w in l and math.hypot(p[0]-a[0],p[2]-a[1])<1: o[n]=h.group(1)
    keep(**o); return o
def zz(): k=keep(); return {n:vals("get %s GreebleZone.currentlyVisible"%k[n])[0] for n in ("case","flare","b","c")}
def stuff(p,metres=1.6):
    """what stands within `metres` of a place (not the player's own), active"""
    q=g.run("type Transform 12 max=3000",errors_ok=True)[0]; out=[]
    for l in q.lines:
        a=s.PLACE.search(l)
        if a and e2e.dist(tuple(float(v) for v in a.groups()),p)<metres and "player/" not in l: out.append(re.sub(r"\s+"," ",l.strip()).split(" (")[0].split("/",2)[-1] if "Pool_" in l else re.sub(r"\s+"," ",l.strip())[:90])
    return out
