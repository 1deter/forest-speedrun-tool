# the 14 turned things at the rests: what, where, by how much
for n in ("rest0","rest1"):
    v=BB.ALL.differences(BB.of_run(r,n),[u for u in BB.ALL.things((r.folder/("replay-%s.txt"%n)).read_text(encoding="utf-8")) if BB.still(u)]); show(n,[(q[0],q[1].mesh,q[1].verts,q[1].root,[round(c,1) for c in q[1].p],q[2]) for q in v if q[0] in BB.WRONG][:4])
# T-2331: a run at the lake's shore that holds no bird
AP="static:UnityEngine.Application"; US="static:TheForestQualitySettings UserSettings.MotionBlur"; OP=LP+" ImageEffectOptimizer."; TE="static:UnityEngine.Terrain activeTerrain.detailObjectDistance"
vl=lambda *l:[(q.error or " ".join(q.lines)).split("=",1)[-1].strip()[:70] for q in g.run(*l,errors_ok=True)]
OLD=vl("get %s targetFrameRate"%AP,"get "+US,"get "+TE); show("before",OLD)
PR=["get %sSkipMotionBlur"%OP]+["get MainCamNew PostProcessingBehaviour."+q for q in("profile.motionBlur.enabled","m_MotionBlur.active")]
SPOT=(642,61,402.7); SH="e2e-s30-shore"
birds=lambda m_=1500: S.nearest(r,"lb_Bird",m_)
def quiet(r_,out):
    g.run("tp %g %g %g 90"%SPOT,*S.tilt(5)); out["b"]=[]
    for i in range(7): out["b"].append([(h,[round(c) for c in a]) for h,a in birds()][:3]); g.run("wait 1")
    S.moment(r,out,"sea")
b.clean(r); o7=S.film(r,SH,[(1.5,quiet,None),(0,("wait 0.5",),"end")],state={"hands":True})
show("live birds in the run",o7["b"],{k:round(v["t"],2) for k,v in o7["at"].items()}); show([l[30:200] for l in o7["said"] if "actor" in l]); show("actor lines",[l[:90] for l in raw(SH) if re.match(r"(a|ac|actor)[a-z]*\|",l)][:8])
