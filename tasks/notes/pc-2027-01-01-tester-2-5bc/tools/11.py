# T-1582: a gate and a rack of before the run, turned and filled in it and left so. WATCH, back to 0, ESC
r.step="5b-2"; R36=r.shared("36_building_run"); BB.clean(r); GA,RA={},{}
def ready(r):
    GA["at"]=up("WallDefensiveGate",636,-711); RA["at"]=up("WeaponRack",654,-711); h=BB.of(r,"WallDefensiveGate",*GA["at"],9)[0][1]; GA["at"]=(h[0],h[2]); show(GA,RA); return M.to_start(r)
def seen(k,n): return lambda r,out:(g.run(*BB.look_at(*(GA if k=="g" else RA)["at"],back=7)),BB.seen(n,*(GA if k=="g" else RA)["at"],7)(r,out))
def hang(r,out):
    at=RA["at"]; r.racks_before=set(); g.run(S.add(87,5),errors_ok=True); was=R36.holds(r,"WeaponRack",at)
    for lines in R36.tries(r,"WeaponRack",at,87):
        g.run(*lines,errors_ok=True)
        if R36.holds(r,"WeaponRack",at)!=was: break
    show("rack",was,"->",R36.holds(r,"WeaponRack",at))
out=S.film(r,"e2e-5b-left",[(1.5,seen("g","gate-shut"),None),(0,seen("r","rack-empty"),None),(0,lambda r,out:R36.turn(GA["at"],"gate-open",False)(r,out),None),(0,hang,None),(0,seen("r","rack-full"),None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":ready})
show("changed: gate",BB.changed(r,"gate-shut","gate-open"),"rack",BB.changed(r,"rack-empty","rack-full"))
def live(n,at): return BB.drawn(r,n,at[0],at[1],7)
a=[live("live-g1",GA["at"]),live("live-r1",RA["at"])]
mk=S.show(r,"e2e-5b-left"); N=("gate-shut","rack-empty","gate-open","rack-full"); BB.same(r,out,N,"a gate and a rack left changed: before and after"); S.beside(r,out,N,"shut and empty, then as in the run",crop=None)
BB.same(r,out,("gate-shut","rack-empty"),"back to the beginning: shut and empty again",tag="again"); g.run(*S.stand(r,0.05)); z=[live("zero-g",GA["at"]),live("zero-r",RA["at"])]
run=[BB.of_run(r,"gate-shut"),BB.of_run(r,"rack-empty")]
df=lambda p,q: [(d[0],d[1].root[:30],d[1].mesh) for d in BB.ALL.differences(p,q) if d[0] in BB.WRONG and BB.MADE.search(d[1].root)] if p and q else "no list"
show("at 0 s against shut / empty:",[df(run[i],z[i])[:5] for i in (0,1)])
S.over(r,mk); b2=[live("live-g2",GA["at"]),live("live-r2",RA["at"])]; show("after ESC against before WATCH:",[df(a[i],b2[i])[:5] for i in (0,1)],"rack",R36.holds(r,"WeaponRack",RA["at"]))
