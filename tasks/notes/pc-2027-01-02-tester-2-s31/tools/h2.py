# T-2252 again, shorter: a picture 0.3, 1 and 2 s after the hit, the drawn blood of the view's camera read beside each; left at a red moment with the own screen clean
t00=time.time(); r.cheats(GodMode=True,NoEnemies=True); g.run("release all"); F35=P.load_file(e2e.ROOT/"tests"/"rounds"/"35_fights.py","r35h"); ST_=LP+" Stats."
num=lambda q:[S.number(z) for z in q]
CAM_=re.search(r"#-?\d+"," ".join(g.run("get static:UnityEngine.Camera main.gameObject")[0].lines)).group(0); PV="get %s BleedBehavior.prevBloodAmount"%CAM_
BQ=[PV,"get static:BleedBehavior BloodAmount","get %sHealth"%ST_]
def clean(): g.run("call %sGotCleanReal"%ST_,"set static:BleedBehavior BloodAmount 0","set %sHealth 100"%ST_,"set %sHealthTarget 100"%ST_,errors_ok=True)
R_={}
def hitrun(r_,out):
    S.moment(r,out,"clean"); R_["clean"]=num(g.run(*BQ)); r.cheats(GodMode=False,NoEnemies=False); g.run("wait 1"); [F35.call(r,"male",v) for v in (1.5,2,2.5)]; end=time.time()+25
    while time.time()<end:
        F35.angry(r); q=num(g.run(*BQ,"wait 0.05"))
        if q[2]<99.5:
            g.run("set %sHealth 100"%ST_,"set %sHealthTarget 100"%ST_,"wait 0.2")
            for n,w_ in (("r0",.3),("r1",.5),("r2",.1)): R_[n+"<"]=num(g.run(*BQ)); S.moment(r,out,n); R_[n]=num(g.run(*BQ,"set %sHealth 100"%ST_,"wait %g"%w_))[:3]
            break
    r.cheats(GodMode=True,NoEnemies=True); g.run("wait 1")
SB2="e2e-s31-red%s"%time.strftime("%M%S"); clean(); OH=S.film(r,SB2,[(1.5,None,None),(0,hitrun,None),(0,("wait 0.3",),"end")],state={"hands":True})
show("film",round(time.time()-t00,1),{k:round(v["t"],2) for k,v in OH["at"].items()},"live, drawn/blood/health just before and after each picture",R_)
b.clean(r); clean(); g.run("wait 2"); show("own before",num(g.run(*BQ))); mk=S.show(r,SB2); S.view(r,"FirstPerson")
def rd(n): g.run(*S.stand(r,OH["at"][n]["t"])); return num(g.run(*BQ))[:2]
names=[n for n in ("clean","r0","r1","r2") if n in OH["at"]]
for n in names: show("paused at",n,rd(n)); r.shot("re-"+n)
show("jump back to clean",rd("clean"),"and to red",rd("r0")); x.leave(r); g.run("wait 0.2"); show("after ESC, left at a red moment",num(g.run(*BQ))); r.shot("h2-esc")
show(errs(mk),[l[:200] for l in r.said(mk).splitlines() if "blood" in l.lower() and "Bridge" not in l][:5],"total",round(time.time()-t00,1)); crop([v for n in names[1:] for v in ("run-"+n,"re-"+n)]+["re-clean","h2-esc"],"h2",(0,0,1,1),640)
