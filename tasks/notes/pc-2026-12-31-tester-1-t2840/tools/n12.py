def hp_(h):
    a=re.search(r"= (-?[\d.]+)",rd("get %s EnemyHealth.Health"%h)[0]); return float(a.group(1)) if a else 99
def quick(tag,stay=(0.1,1.5,3,5,8,11,14.5)):
    g.run("release all"); f0.holding(g) and f0.move(g)
    g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 0.4",*s.tilt(15)); r.cheats(GodMode=True,NoEnemies=False); had=set(roots()); h,_=male(6); m=r.mark(); pretype(W)
    g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health 5"%h,"call %s EnemyHealth.Burn"%h); end=time.time()+15
    while hp_(h)>0 and time.time()<end: time.sleep(.05)
    t0=time.time(); at=pos(h); g.run("tp %.2f %.2f %.2f 270"%(at[0]+3,P1[1],at[2]),*s.tilt(35),"wait 0.3"); lv=fresh(had,DROP); g.run("call %s %s.Enter false"%(e2e.PLUGIN,LINE),errors_ok=True); t1=time.time()
    r.until("replay on",lambda:x.on(r),20); t2=time.time(); show(tag,"WATCH asked %.1f, on %.1f s after the fall"%(t1-t0,t2-t0),"club before it",lv,"fell at",at); s.view(r,"Free"); c=None
    for w in stay:
        while time.time()-t2<w: time.sleep(.03)
        n=fresh(had,DROP); c=pos(list(n)[0]) if n else at; g.run(CAM%(c[0]+2.4,c[1]+2.6,c[2],45,270),"wait 0.1"); pic("%s-%g"%(tag,w)); show("+%.1f"%(time.time()-t2),"T",x.get(r,"_clock.T"),"drops",[v[:75] for v in n.values()],"body",list(fresh(had,r"_Dummy\(Clone\)")))
    x.leave(r); r.cheats(NoEnemies=True); r.until("its body",lambda:fresh(had,r"_Dummy\(Clone\)"),12); g.run("wait 1"); n=fresh(had,DROP); show("after",n); near_(pos(list(n)[0]) if n else at); pic(tag+"-after"); show("LOG",*["\n  "+l for l in seen(m)])
quick("q1")
