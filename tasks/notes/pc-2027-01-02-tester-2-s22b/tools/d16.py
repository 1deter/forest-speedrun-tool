# a second creepy, killed in flames: live flames by the run's clock, then the replay's
def actk(kind):
    def f(r,out):
        r.cheats(GodMode=True,NoEnemies=False); r.shared("run_report").spawn(r,kind,7); r.until("a creepy",lambda: len(R34.alive(r))>0,20); h,at=R34.alive(r)[0]; out["who"]=[l.strip()[:60] for l in g.run("type EnemyHealth 40",errors_ok=True)[0].lines][:1]
        g.run(*S.before_it(at,7,5),"wait 0.5","call %s EnemyHealth.Burn"%h,"wait 1.5"); out["kill"]=round(S.number(g.run(S.elapsed(r))[0]),2); g.run("call %s EnemyHealth.Hit 9000"%h,errors_ok=True); z=time.time(); o=out.setdefault("o",[])
        while time.time()-z<9:
            a=g.run(S.elapsed(r),"find CreepyFireBody 90","wait 0.4",errors_ok=True); o.append((round(S.number(a[0]),1),sum("(Clone)" in l and "[inactive]" not in l for l in a[1].lines)))
            if len(o)==5: S.moment(r,out,"body")
    return f
for kind in ("armsy","vags"):
    t0=time.time(); ok_=S.film(r,"e2e-s22-k2"+kind,[(1.0,actk(kind),None),(0,("wait 0.5",),"end")],state={"hands":True}); r.cheats(NoEnemies=True); show(kind,ok_["who"],"killed at",ok_["kill"],"live",ok_["o"][::2])
    mk=S.show(r,"e2e-s22-k2"+kind); S.view(r,"FirstPerson"); g.run(*S.stand(r,ok_["kill"]-1)); g.run(TG); o=[]; z=time.time()
    while time.time()-z<5: a=g.run("get %s._clock.T"%RC)[0]; o.append((round(S.number(a),1),nf())); g.run("wait 0.3")
    S.hold(r); S.played(r,ok_["at"]["body"]["t"],1); r.shot("k2-"+kind); show("replay",o,"bodies",[l.strip()[:80] for l in g.run("find ForestOverlay_Body 90",errors_ok=True)[0].lines][:3]); x.leave(r); show("s",round(time.time()-t0),errs(mk)[:2])
