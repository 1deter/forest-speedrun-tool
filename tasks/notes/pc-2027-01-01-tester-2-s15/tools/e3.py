ME_=sb.ME; r.option("features.Game","on"); [r.option(s_,"off") for s_ in ("game.godmode",)]; r.cheats(GodMode=False,NoEnemies=True); r.option("game.godmode","on"); g.run("wait 0.4")
ST=("get static:Cheats GodMode","get %s Stats.Health"%ME_,"get static:BleedBehavior BloodAmount","get %s FpCharacter.clampInputVal"%ME_,"get static:ForestOverlay.Game.DeathTools NoStagger")
def st2(): return [sb.value(b_) if not b_.error else b_.error[:60] for b_ in g.run(*ST,errors_ok=True)]
def fall(tag,vy=12):
    g.run("tp %.2f %.2f %.2f 270"%(F.X,95.1,F.Z),"wait 1","set %s Stats.Health 100"%ME_,"set static:BleedBehavior BloodAmount 0","wait 0.3"); a_=st2(); mk_=r.mark()
    q=g.run("set player Rigidbody.velocity 0,%g,0"%vy,"wait 0.9",*sum([("get player Transform.position.y",ST[1],ST[2],ST[3],"wait 0.1") for _ in range(22)],()),errors_ok=True)
    v=[sb.value(b_) or (b_.error or "")[:30] for b_ in q if b_.error or (b_.lines and "=" in b_.lines[0])]; v=[v[i:i+4] for i in range(0,len(v),4)]; show(tag,"before",a_); [show("  ",w_) for k_,w_ in enumerate(v) if k_==0 or w_[1:]!=v[k_-1][1:] or k_%7==0]; pic("e3-"+tag)
    show([l[:170] for l in r.said(mk_).splitlines() if re.search("stagger|landing|fall",l,re.I)][:4])
fall("on")
r.option("features.Game","off"); g.run("wait 0.5"); fall("off"); g.run("set %s Stats.Health 100"%ME_); end()
