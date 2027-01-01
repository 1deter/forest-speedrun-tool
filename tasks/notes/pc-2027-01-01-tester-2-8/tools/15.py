# T-2329 6: two hits at one moment: those round 35 calls, God mode off, no armour, his health read all the time; the hit marks of the run and the log's hit lines beside it
r.step="15"; BB.clean(r); sid="e2e-58-hits"; c5=r.shared("05_clock_start"); c35=r.shared("35_fights"); k0=r.mark()
def fight(r_,o):
    r.cheats(GodMode=True,NoEnemies=False); g.run("set static:Cheats GodMode false"); hp=[]; end=time.time()+40; q=[c5.HEALTH,S.elapsed(r)]
    o["arm"]=g.run("get player PlayerStats.Armor",errors_ok=True)[0].lines
    while time.time()<end:
        b_=g.run("set player PlayerStats.HealthTarget 100","set player PlayerStats.Health 100",*c5.angry(g)[:12],*([S.elapsed(r),c5.HEALTH]*50),errors_ok=True,timeout=60)[-100:]
        hp+=[(S.number(b_[i]),S.number(b_[i+1])) for i in range(0,100,2)]
    g.run("set static:Cheats GodMode true"); o["hp"]=[h for h in hp if None not in h]
S.film(r,sid,[(1.5,fight,None),(0,("wait 0.5",),"end")],state={"hands":True},armed=c35.called); o=S.known(r,sid); r.cheats(GodMode=True,NoEnemies=True)
h=o["hp"]; d=[(round(b_[0],3),round(b_[1]-a[1],1)) for a,b_ in zip(h,h[1:]) if b_[1]-a[1]<-.5]
show("came",o.get("came"),"armour",o["arm"],"reads",len(h),"falls",d)
show("log",[l[-110:] for l in r.said(k0).splitlines() if "hit-by-enemy" in l][:40])
show("marks",[l[:80] for l in raw(sid) if re.match(r"e\|",l)][:60])
