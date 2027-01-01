ME_=sb.ME; clock=r.shared("05_clock_start"); RR=r.shared("run_report"); r.cheats(NoEnemies=False)
ST=("get static:Cheats GodMode","get %s Stats.Health"%ME_,"get static:BleedBehavior BloodAmount")
st2=lambda: [sb.value(b_) for b_ in g.run(*ST,errors_ok=True)]
r.option("features.Game","on"); g.run("tp %.2f %.2f %.2f 270"%(F.X,95.1,F.Z),"wait 0.5"); RR.spawn(r,"male",5); g.run("wait 3","set %s Stats.Health 100"%ME_,"set static:BleedBehavior BloodAmount 0"); show("before",st2(),"dead",g.get(ME_,"Stats.Dead")); mk_=r.mark(); end_=time.time()+28; n_=0; low=100; blood=0
while time.time()<end_ and n_<2:
    a_=clock.angry(g)
    if a_: g.run(*a_,errors_ok=True)
    s_=st2(); low=min(low,float(s_[1])); blood=max(blood,float(s_[2])); k_=r.log.since(mk_).count("hit-by-enemy")
    if k_>n_: n_=k_; pic("e8-on%d"%n_)
show("hits",n_,"lowest health",low,"most blood",blood,"after",st2()); g.run("call static:UnityEngine.Time set_timeScale 1",errors_ok=True); r.cheats(NoEnemies=True); end()
