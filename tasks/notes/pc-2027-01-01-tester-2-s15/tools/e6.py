ME_=sb.ME; clock=r.shared("05_clock_start"); RR=r.shared("run_report"); r.cheats(NoEnemies=False)
ST=("get static:Cheats GodMode","get %s Stats.Health"%ME_,"get static:BleedBehavior BloodAmount")
st2=lambda: [sb.value(b_) for b_ in g.run(*ST,errors_ok=True)]
g.run("tp %.2f %.2f %.2f 270"%(F.X,95.1,F.Z),"wait 0.5"); RR.spawn(r,"male",5); g.run("wait 3")
for tag in ("off","on"):
    r.option("features.Game",tag); g.run("wait 0.4","set %s Stats.Health 100"%ME_,"set %s Stats.HealthTarget 100"%ME_,"set static:BleedBehavior BloodAmount 0"); show(tag,"before",st2()); mk_=r.mark(); end_=time.time()+22; hit=False
    while time.time()<end_ and not hit:
        g.run(*clock.angry(g),errors_ok=True); s_=st2(); hit="hit-by-enemy" in r.log.since(mk_) or float(s_[1])<99
        if hit: pic("e6-"+tag); show("at the hit",s_)
    show(tag,"hit",hit,"after",st2(),re.findall(r"Game event: hit-by-enemy[^\r\n]*",r.said(mk_))[:3])
r.cheats(NoEnemies=True); end()
