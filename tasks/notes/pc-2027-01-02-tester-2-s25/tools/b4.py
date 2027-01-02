# T-2888 1, 2 again, the cannibals that come at ten times the speed taken away (they broke the rack)
def away():
    e_=S.nearest(r,"EnemyHealth",120)
    if e_: g.run(*["destroy %s"%v[0] for v in [ (S.value(g.run("get %s Transform.root"%q[0],errors_ok=True)[0]) or "",) for q in e_] if 0] or ["wait 0.01"],*["call %s GameObject.SetActive false"%q[0] for q in e_],errors_ok=True)
    return len(e_)
def dry(sec=90):
    n=0; fast(10); z=time.time()
    while time.time()-z<sec:
        n+=away(); f_=R33.foods(r,FB)
        if not f_ or all(v[1]!="Cooking" for v in f_): break
        g.run("wait 3")
    fast(1); show("taken away",n,"real s",round(time.time()-z))
R33.again(r,SR); rs("raw"); rk("rk-raw"); mk=r.mark(); dry(); rs("dried"); rk("rk-done"); R33.again(r,SR); rs("RESTART 1"); g.run("wait 2.5"); rs("3 s on"); rk("rk-re1"); keeper(mk)
