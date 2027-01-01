clock=r.shared("05_clock_start"); ME_=sb.ME; r.cheats(NoEnemies=False)
for s_ in ("game.godmode","game.noblood","game.nostagger"): r.option(s_,"on")
ST=("get static:Cheats GodMode","get %s Stats.Health"%ME_,"get static:BleedBehavior BloodAmount","get %s FpCharacter.clampInputVal"%ME_,"get static:ForestOverlay.Game.DeathTools NoStagger")
def st2(): return [sb.value(b_) if not b_.error else b_.error[:60] for b_ in g.run(*ST,errors_ok=True)]
def fall(tag):
    g.run("tp %.2f %.2f %.2f 270"%(F.X,95.1,F.Z),"wait 1","set %s Stats.Health 100"%ME_,"set static:BleedBehavior BloodAmount 0","wait 0.3"); a_=st2()
    mk_=r.mark(); q=g.run("tp %.2f %.2f %.2f 270"%(F.X,95.1+8,F.Z),"wait 1.25",*sum([(ST[1],ST[2],ST[3],"wait 0.12") for _ in range(10)],()),errors_ok=True)
    v=[sb.value(b_) for b_ in q if b_.lines and "=" in b_.lines[0]]; show(tag,"before",a_,"Health/Blood/clamp:",v); pic("e2-"+tag); show([l[:170] for l in r.said(mk_).splitlines() if "stagger" in l.lower() or "fall" in l.lower() or "God" in l][:4])
fall("on")
r.option("features.Game","off"); g.run("wait 0.5"); show("Game off",st2()); fall("off"); g.run("set %s Stats.Health 100"%ME_); end()
