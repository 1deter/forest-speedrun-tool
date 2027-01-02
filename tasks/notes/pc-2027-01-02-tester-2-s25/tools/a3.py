# T-2287 4 (a creepy killed with its burn on: the body takes the flames) and 5 (a cannibal, lit, killed 2 s later)
import subprocess,shutil,glob
S.show(r,SID); S.view(r,"FirstPerson"); S.played(r,12.288,1.0); a=flames(CK); g.run(*S.stand(r,a[0])); c=flames(CK); show("before the swap: played and paused at",a[0],[v[1:4] for v in a[1]],"jumped to",c[0],near(c[1],a[1])); x.leave(r)
def track(sid):
    """the body's lines of the run's file: when it came, its flames in and out"""
    f=sorted(glob.glob("C:/ForestCopies/2/BepInEx/config/ForestOverlay/runs/%s/*.fpk"%sid))[-1]; to="C:/ForestCopies/s25/%s.run.fpk"%sid; shutil.copy(f,to)
    subprocess.run(["dotnet","run","-c","Release","--no-build","--project",str(e2e.ROOT/"tools/RunUnpack"),"--",to],capture_output=True); l=open(to[:-4],"rb").read().decode("utf-8","replace").splitlines()
    return [v[:110] for v in l if v.startswith("c|")],[v[:90] for v in l if v.startswith("cf|")]
def pair(sid,kind,wait,dmg,what):
    t0=time.time(); mk=r.mark(); global flames_
    o_=S.film(r,sid,[(1.0,burnw(kind,wait,dmg,9,"body",what),None),(0,("wait 0.5",),"end")],state={"hands":True}); r.cheats(NoEnemies=True); small("run-body",sid+"-run")
    b_,cf=track(sid); show(kind,"lit",o_["lit"],"killed",o_["kill"],"body",b_,cf); S.show(r,sid); S.view(r,"FirstPerson"); rp=[]; g.run(*S.stand(r,o_["kill"]-.5)); g.run("call %s._clock.TogglePause"%RC); z=time.time()
    while time.time()-z<8: rp.append(flames(CK,what=what))
    S.hold(r)
    for t,f in o_["o"]:
        u=min(rp,key=lambda v: abs(v[0]-t)); show("run",t,len(f),"on",sorted({str(v[5])[-45:] for v in f})[:2],"| replay",u[0],len(u[1]),near(f,u[1]),[v[4] for v in f],[v[4] for v in u[1]])
    S.played(r,o_["at"]["body"]["t"],1.5); r.shot("rp"); small("rp",sid+"-rep"); x.leave(r); g.run("wait 0.4"); show("left",[l[:90] for l in g.run("find %s 300 max=60"%what,errors_ok=True)[0].lines if "ForestOverlay" in l][:3],errs(mk)[:3],"s",round(time.time()-t0)); return o_
def burnw(kind,wait,dmg,sec,name,what):
    def f(r,out):
        r.cheats(GodMode=True,NoEnemies=False); r.shared("run_report").spawn(r,kind,7); r.until("an enemy",lambda: len(R34.alive(r))>0,20); h,at=R34.alive(r)[0]
        q=g.run(*S.before_it(at,7,5),"wait 0.5","call %s EnemyHealth.Burn"%h,S.elapsed(r),"wait %g"%wait,S.elapsed(r),"call %s EnemyHealth.Hit %d"%(h,dmg),errors_ok=True); out["lit"]=S.number(q[-4]); out["kill"]=S.number(q[-2]); z=time.time(); o=out.setdefault("o",[]); p_=0
        while time.time()-z<sec:
            o.append(flames(S.elapsed(r),True,what))
            if not p_ and time.time()-z>3: S.moment(r,out,name); p_=1
            g.run("wait 0.1")
    return f
O4=pair("e2e-s25-onbody","armsy",.3,9000,"CreepyFireBody")
