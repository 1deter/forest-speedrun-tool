# T-2252: a run in which a real cannibal hits him; the blood's own number and the picture at the hit, live, and the replay paused there by a jump
r.cheats(GodMode=True,NoEnemies=True)
F35=P.load_file(e2e.ROOT/"tests"/"rounds"/"35_fights.py","r35h"); ST_=LP+" Stats."; t00=time.time()
r.cheats(GodMode=True,NoEnemies=True); g.run("release all"); BQ=["get static:BleedBehavior BloodAmount","get %sHealth"%ST_]; num=lambda q:[S.number(z) for z in q]
VB=lambda cam:"get %s BleedBehavior.prevBloodAmount"%cam
def clean(): g.run("call %sGotCleanReal"%ST_,"set static:BleedBehavior BloodAmount 0","set %sHealth 100"%ST_,"set %sHealthTarget 100"%ST_,errors_ok=True)
H_={}
def hitrun(r_,out):
    S.moment(r,out,"clean"); r.cheats(GodMode=False,NoEnemies=False); g.run("wait 1"); [F35.call(r,"male",v) for v in (1.5,2,2.5)]; end=time.time()+25; k=0; TR=[]; globals().update(TR_=TR)
    while time.time()<end and k<3:
        F35.angry(r); q=num(g.run(*BQ)); h_=me(); TR.append((min([round(math.hypot(h_[0]-p_[0],h_[2]-p_[2]),1) for _,p_ in F35.bodies(r)] or [99]),q))
        if q[1]<99.5 or q[0]>0.05:
            S.moment(r,out,"hit%d"%k); H_[k]=num(g.run(*BQ)); k+=1; g.run("set %sHealth 100"%ST_,"set %sHealthTarget 100"%ST_)
        g.run("wait 0.1")
    r.cheats(GodMode=True,NoEnemies=True); g.run("wait 3"); S.moment(r,out,"faded")
SB2="e2e-s31-hit%s"%time.strftime("%M%S"); clean(); OH=S.film(r,SB2,[(1.5,None,None),(0,hitrun,None),(0,("wait 0.3",),"end")],state={"hands":True},more=("static:BleedBehavior BloodAmount",ST_.replace("static","static",1)+"Health"))
show("nearest, blood, health",TR_[::4]); show("film",round(time.time()-t00,1),{k:(round(v["t"],2),str(v.get("more"))[:120]) for k,v in OH["at"].items()},H_)
b.clean(r); clean(); mk=S.show(r,SB2); S.view(r,"FirstPerson"); CB="get %s._replayCam.Camera.gameObject BleedBehavior.prevBloodAmount"%RC
names=[n for n in ("clean","hit0","hit1","hit2","faded") if n in OH["at"]]
def rd(n): g.run(*S.stand(r,OH["at"][n]["t"])); q=g.run("find ForestOverlay_Replay",CB,BQ[0],errors_ok=True); return [z.error[:60] if z.error else S.value(z) for z in q[1:]]
for n in names: show("paused at",n,rd(n)); r.shot("re-"+n)
show("jump back to clean",rd("clean")); r.shot("re-back"); show("and to the hit",rd(names[1])); x.leave(r); g.run("wait 0.3"); show("after ESC, left at a red moment",num(g.run(*BQ))); r.shot("h1-esc"); show(errs(mk),[l[:200] for l in r.said(mk).splitlines() if "blood" in l.lower()][:5],"total",round(time.time()-t00,1))
ns=["hit0","faded","clean"]; crop([v for n in names[:4] for v in ("run-"+n,"re-"+n)]+["re-back","h1-esc"],"h1",(0,0,1,1),560)
