# T-2311 step 6: the scale of the flames on a cannibal's body, run and replay
R34=r.shared("34_burning")
def scl(word):
    o=[]
    for l in g.run("find Fire 60 max=200",errors_ok=True)[0].lines:
        nm=l.split("  ")[0]
        if "(Clone)" in l and re.search(r"Fire\w*\(Clone\)\s*\(",l) and ("ForestOverlay_Actor" in l)==(word=="copy") and "[inactive]" not in l:
            h_=re.search(r"#-?\d+",l).group(0); q=g.run("get %s Transform.lossyScale"%h_,errors_ok=True)[0]; o.append((l.strip()[l.strip().rfind("/")+1:][-60:] if "/" in l else l.strip()[:60],nums(q)[:1]))
    return o
def act(r,out):
    r.cheats(GodMode=True,NoEnemies=False); r.shared("run_report").spawn(r,"male",5); r.until("a cannibal",lambda: len(R34.alive(r))>0,20); h,at=R34.alive(r)[0]
    g.run(*S.before_it(at,5,5),"wait 0.6","call %s EnemyHealth.Burn"%h,"wait 1.2"); out["s1"]=scl("run"); S.moment(r,out,"lit"); g.run("call %s EnemyHealth.Hit 5000"%h,"wait 1.2",errors_ok=True); out["s2"]=scl("run"); S.moment(r,out,"dead"); g.run("wait 1")
of_=S.film(r,"e2e-s22-body",[(1.0,act,None),(0,("wait 0.5",),"end")],state={"hands":True}); r.cheats(NoEnemies=True); show("run lit",of_["s1"],"dead",of_["s2"])
mk=S.show(r,"e2e-s22-body"); S.view(r,"FirstPerson")
for n in ("lit","dead"): S.played(r,of_["at"][n]["t"],1); show("replay",n,scl("copy")); r.shot("bd-"+n)
x.leave(r); show(errs(mk)[:3]); pr=[]
for n in ("lit","dead"):
    for a_,b_ in (("run-"+n,"m"+n),("bd-"+n,"n"+n)): small(a_,b_,None,430); Image.open("C:/ForestCopies/s22-%s.jpg"%b_).save(r.folder/(b_+".jpg")); pr.append(b_)
sheet("body",pr,2); Image.open(r.folder/"body.jpg").save("C:/ForestCopies/s22-body.jpg")
