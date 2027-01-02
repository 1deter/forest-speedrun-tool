# T-2287 1, 2: the old kept run; a creepy lit, killed 3 s later; each flame's place, particles, parent by the run's clock
def small(n,out=None,box=None,w=800):
    i=Image.open(r.folder/(n+".png")).convert("RGB"); i=i.crop(box) if box else i; i=i.resize((w,int(i.height*w/i.width)),Image.LANCZOS); i.save("C:/ForestCopies/s25-%s.jpg"%(out or n),quality=85)
R34=r.shared("34_burning"); RC=S.runner(r)
try: show("old run: cf lines",sum(l.startswith("cf|") for l in raw("e2e-s22-armsy")))
except Exception as e: show("old run",repr(e)[:150])
def flames(clock,par=False,what="CreepyFireBody"):
    """(clock, [(handle, x, y, z, particles, parent)]) of the visible flames"""
    a=g.run(clock,"find %s 90 max=60"%what,errors_ok=True); hs=[]
    for l in a[1].lines:
        h=re.search(r"#-?\d+",l)
        if h and "[inactive]" not in l and ("(Clone)" in l or "ForestOverlay" in l): hs.append(h.group(0))
    q=[]
    for h in hs: q+=["get %s Transform.position"%h,"get %s ParticleSystem.particleCount"%h]+(["get %s Transform.parent"%h] if par else [])
    k=3 if par else 2; b_=g.run(*q,errors_ok=True,timeout=60) if q else []; o=[]
    for i,h in enumerate(hs):
        if len(nums(b_[i*k]))<3: continue      # gone since the list was read
        o.append((h,)+tuple(round(v,2) for v in nums(b_[i*k]))+(None if b_[i*k+1].error else S.number(b_[i*k+1]),)+((b_[i*k+2].lines[:1] or [b_[i*k+2].error],) if par else ()))
    return (round(S.number(a[0]) or -1,2),o)
def burn(kind,wait,dmg,sec,name):
    def f(r,out):
        r.cheats(GodMode=True,NoEnemies=False); r.shared("run_report").spawn(r,kind,7); r.until("an enemy",lambda: len(R34.alive(r))>0,20); h,at=R34.alive(r)[0]
        b_=g.run(*S.before_it(at,7,5),"wait 0.5","call %s EnemyHealth.Burn"%h,S.elapsed(r)); out["lit"]=S.number(b_[-1]); g.run("wait %g"%wait); out["kill"]=S.number(g.run(S.elapsed(r),"call %s EnemyHealth.Hit %d"%(h,dmg),errors_ok=True)[0]); z=time.time(); o=out.setdefault("o",[]); pic_=0
        while time.time()-z<sec:
            o.append(flames(S.elapsed(r),True)); free=[v for v in o[-1][1] if "null" in str(v[5]) or "none" in str(v[5]).lower()]
            if free and not out.get("swap"): out["swap"]=o[-1][0]
            if out.get("swap") and not pic_ and o[-1][0]>=out["swap"]+1.7: S.moment(r,out,name); pic_=1
            g.run("wait 0.15")
        if not pic_: S.moment(r,out,name)
    return f
def brief(o): return [(t,len(f),f[0][1:5] if f else None) for t,f in o]
SFX='b'; t0=time.time(); mk=r.mark(); OA=S.film(r,"e2e-s25-armsy"+SFX,[(1.0,burn("armsy",3,9000,12,"body"),None),(0,("wait 0.5",),"end")],state={"hands":True}); r.cheats(NoEnemies=True)
show("lit",OA["lit"],"killed",OA["kill"],"swap",OA.get("swap"),"pic",OA["at"]["body"]["t"]); show(brief(OA["o"])); show("parents",[(t,sorted({str(v[5])[:90] for v in f})) for t,f in OA["o"]][::4])
show([l[-190:] for l in r.said(mk).splitlines() if "flames stayed" in l],errs(mk)[:4],"s",round(time.time()-t0))
small("run-body")
