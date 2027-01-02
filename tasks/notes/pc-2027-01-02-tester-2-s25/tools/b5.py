# T-2888 2, 3: after step 1's RESTART: when it is Cooked (age read finely), RESTART raw again, RESTART while raw (same object); dried a third time and eaten
t0=time.time(); mk=r.mark()
def fine():
    fast(10); g.run("wait 38"); last=None; z=time.time()
    while time.time()-z<30:
        f_=R33.foods(r,FB)
        if not f_ or f_[0][1]!="Cooking": break
        last=f_[0][0]; g.run("wait 0.3")
    fast(1); show("last seen raw at age",last,"then",f_)
rs("before"); fine(); rs("dried again"); R33.again(r,SR); rs("RESTART 2"); g.run("wait 3"); rs("3 s on"); R33.again(r,SR); rs("RESTART 3, was raw"); show("s",round(time.time()-t0))
