# T-2311 step 6, the creepy's: an armsy lit and killed; the flames' scale in run and replay
R34=r.shared("34_burning")
def acta(r,out):
    r.cheats(GodMode=True,NoEnemies=False); r.shared("run_report").spawn(r,"armsy",7); r.until("a creepy",lambda: len(R34.alive(r))>0,20); out["who"]=[l.strip()[:70] for l in g.run("type EnemyHealth 40",errors_ok=True)[0].lines][:3]; h,at=R34.alive(r)[0]
    g.run(*S.before_it(at,7,5),"wait 0.6","call %s EnemyHealth.Burn"%h,"wait 1.2"); out["s1"]=scl("run"); S.moment(r,out,"lit"); g.run("call %s EnemyHealth.Hit 9000"%h,"wait 1.5",errors_ok=True); out["s2"]=scl("run"); S.moment(r,out,"dead"); g.run("wait 1")
oa=S.film(r,"e2e-s22-armsy",[(1.0,acta,None),(0,("wait 0.5",),"end")],state={"hands":True}); r.cheats(NoEnemies=True); show(oa["who"],"run lit",oa["s1"],"dead",oa["s2"])
mk=S.show(r,"e2e-s22-armsy"); S.view(r,"FirstPerson")
for n in ("lit","dead"): S.played(r,oa["at"][n]["t"],1); show("replay",n,scl("copy")); r.shot("bd-"+n)
x.leave(r); show(errs(mk)[:3],[l for l in r.said(mk).splitlines() if "could not be shown" in l]); pr=[]
for n in ("lit","dead"):
    for a_,b_ in (("run-"+n,"m"+n),("bd-"+n,"n"+n)): small(a_,b_,None,430); Image.open("C:/ForestCopies/s22-%s.jpg"%b_).save(r.folder/(b_+".jpg")); pr.append(b_)
sheet("armsy",pr,2); Image.open(r.folder/"armsy.jpg").save("C:/ForestCopies/s22-armsy.jpg")
