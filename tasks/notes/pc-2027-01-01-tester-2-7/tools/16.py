# the spot made here goes; T-2329 6: pairs of hits, his health read every frame of a run
r.real("key",0,"1c",0.06); g.run("wait 0.8"); show("left",[t_ for t_ in texts("after-del") if t_.startswith("spot ")]); g.run("tab close")
c5=r.shared("05_clock_start"); f=c5.first(r); SID="e2e-7-hits"; FC="get static:UnityEngine.Time frameCount"
def hits(r_,out):
    y=S.lib(r).here(r)[1]; r.cheats(GodMode=True,NoEnemies=False)
    try: c5.attackers(r,f,y); c5.attackers(r,f,y)
    except Exception as e_: out["why"]=str(e_)[:150]
    o=[]; end=time.time()+40; g.run("set static:Cheats GodMode false")
    while time.time()<end:
        b_=g.run("set player PlayerStats.HealthTarget 100","set player PlayerStats.Health 100",*c5.angry(g)[:8],*([S.elapsed(r),c5.HEALTH]*60),errors_ok=True,timeout=60)
        v=b_[-120:]; o+=[(S.number(v[i]),S.number(v[i+1])) for i in range(0,120,2)]
        if min(q[1] or 100 for q in o[-60:])<1: break
    g.run("set static:Cheats GodMode true"); out["hp"]=o
out=S.film(r,SID,[(1.5,hits,"after")],state={"hands":True}); r.cheats(GodMode=True,NoEnemies=True)
o=[q for q in out["hp"] if None not in q]; d=[(round(b_[0],3),round(b_[1]-a[1],1)) for a,b_ in zip(o,o[1:]) if b_[1]-a[1]<-.5 and b_[0]-a[0]<.3]
show(out.get("why"),"reads",len(o),"gap",round((o[59][0]-o[0][0])/59,4),"falls",d[:60])
p=S.lib(r).files(r).runs(SID); show([str(q)[-40:] for q in p])
