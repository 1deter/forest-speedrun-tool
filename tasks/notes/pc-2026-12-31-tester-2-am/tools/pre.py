import re, json
from PIL import Image, ImageStat, ImageChops
s=r.shared("side_by_side"); x=r.shared("replays"); d=r.shared("14_cave_doors"); f31=r.shared("31_far_things"); RU=s.runner(r); TOG="call %s._clock.TogglePause"%RU
FAR="e2e-tam-far"; KEEP=r.folder/"am.json"; ATM="static:TheForestAtmosphere"
def lum(n): return [round(v,1) for v in ImageStat.Stat(Image.open(r.folder/(n+".png")).convert("RGB")).mean]
def errs(m): return [l[:230] for l in r.said(m).splitlines() if ("[Error" in l or "Exception" in l or "[Warning" in l) and "SteamAPI" not in l]
def vals(*l): return [s.value(q) if not q.error else "ERR "+q.error for q in g.run(*l,errors_ok=True)]
def falls():
    k=json.loads(KEEP.read_text()); out=[]
    for h,p,m in k["w"]: out.append((m,)+tuple(vals("get %s LOD_GroupToggle._currentVisibility"%h,"get %s LOD_GroupToggle._mpCheckAllPlayers"%h)))
    return out,"boulder drawn "+vals("get %s MeshRenderer.enabled"%k["body"])[0]
def st(): return dict(zip(("T","behind","scale","paused"),vals("get %s._clock.T"%RU,"get %s._lightBehind"%RU,"get static:UnityEngine.Time timeScale","get %s._clock.Paused"%RU)))
def follow(tag,secs,shots=(),every=0.25):
    t0=time.time(); last=None; left=list(shots); n=0
    while time.time()-t0<secs:
        w=falls(); n+=1
        if w!=last: show("  %s %.1f s"%(tag,time.time()-t0),w); last=w
        if left and time.time()-t0>=left[0]: r.shot("%s-%d"%(tag,left[0])); show("  picture %s-%d"%(tag,left[0]),"at %.1f s"%(time.time()-t0)); left.pop(0)
        time.sleep(every)
    show("  %s: %d reads"%(tag,n))
