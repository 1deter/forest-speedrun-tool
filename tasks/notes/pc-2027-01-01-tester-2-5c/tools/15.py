# T-1580: a cannibal walks into a spike wall trap in the run
r.step="5b-4"; BB.clean(r); T_={}; RR=r.shared("run_report"); CK=r.shared("05_clock_start")
def ready(r): T_["at"]=up("TrapSpikedWall",636,-711); show(T_,BB.of(r,"trapTrigger",*T_["at"],9)); return M.to_start(r)
def see(n): return lambda r,out:BB.seen(n,*T_["at"],7)(r,out)
def walk(r,out):
    h,p=BB.of(r,"trapTrigger",*T_["at"],9)[0]; r.cheats(GodMode=True,NoEnemies=False); g.run(*BB.look_at(p[0],p[2],back=5)); RR.spawn(r,"male",-1)
    end=time.time()+45; sp=lambda: g.run("get %s trapTrigger.sprung"%h,errors_ok=True)[0].lines[:1]
    while time.time()<end and "True" not in str(sp()):
        for c,_ in CK.cannibals(g)[:3]: g.run("call static:ForestOverlay.Game.BuildProbe Away",errors_ok=True) if 0 else None
        g.run(*CK.angry(g),"wait 0.3",errors_ok=True); near=S.nearest(r,"mutantAI",30)[:2]
        if time.time()>end-25 and near: g.run("set %s Transform.position %.2f,%.2f,%.2f"%(near[0][0],p[0],p[1]+0.3,p[2]+3),errors_ok=True)
    out["sprung"]=sp(); show("sprung",out["sprung"],"cannibals",S.nearest(r,"mutantAI",30)[:3]); S.moment(r,out,"spikes-hit"); g.run("wait 2.5"); see("spikes-sprung")(r,out); S.moment(r,out,"spikes-after")
out=S.film(r,"e2e-5b-spikes",[(1.5,lambda r,out:g.run(*BB.look_at(*T_["at"],back=6)),None),(0,see("spikes-set"),None),(0,walk,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":ready})
show("changed",BB.changed(r,"spikes-set","spikes-sprung")); mk=S.show(r,"e2e-5b-spikes"); N=("spikes-set","spikes-sprung"); BB.same(r,out,N,"a spike wall a cannibal walked into"); S.beside(r,out,("spikes-set","spikes-hit","spikes-after"),"the spikes at their moment, the victim with them",crop=None); S.over(r,mk); r.cheats(GodMode=True,NoEnemies=True)
