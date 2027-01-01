# T-2329 6 again: Virginia alone, his health and the clock read without a gap, put back to 100 by the same batch
r.step="17"; BB.clean(r); sid="e2e-58-hits3"; c5=r.shared("05_clock_start"); c35=r.shared("35_fights"); k0=r.mark()
def bigs(r_,o): c35.awake(r); [(c35.call(r,"vags",4+i),g.run("wait 2")) for i in range(2)]
UP=["set player PlayerStats.HealthTarget 100","set player PlayerStats.Health 100"]
def fight(r_,o):
    g.run("set static:Cheats GodMode false"); hp=[]; end=time.time()+30
    while time.time()<end:
        ln=[]
        for j in range(8): ln+=UP+(c5.angry(g)[:4] if j==0 else [])+[S.elapsed(r),c5.HEALTH]*30
        b_=g.run(*ln,errors_ok=True,timeout=60); b_=[q for q in b_ if q.cmd in (S.elapsed(r),c5.HEALTH)]
        hp+=[(S.number(b_[i]),S.number(b_[i+1])) for i in range(0,len(b_)-1,2)]
    g.run("set static:Cheats GodMode true"); o["hp"]=[h for h in hp if None not in h]
S.film(r,sid,[(1.5,fight,None),(0,("wait 0.5",),"end")],state={"hands":True},armed=bigs); r.cheats(GodMode=True,NoEnemies=True); h=S.known(r,sid)["hp"]
show("reads",len(h),"changes",[(round(b_[0],3),round(a[1],1),round(b_[1],1)) for a,b_ in zip(h,h[1:]) if b_[1]-a[1]<-.5])
