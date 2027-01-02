# the rack: done, then RESTART twice, is the raw start raw?
t0=time.time(); mk=r.mark(); R33.again(r,SR); rs("raw"); rk("rk-go"); fast(10); z=time.time()
while time.time()-z<70:
    g.run("wait 40"); f_=R33.foods(r,FB); show(f_)
    if not f_ or f_[0][1]!="Cooking": break
fast(1); rs("done"); R33.again(r,SR); rs("RESTART 1"); rk("rk-re1"); g.run("wait 3"); rs("3 s on"); R33.again(r,SR); rs("RESTART 2")
show([l[-200:] for l in r.said(mk).splitlines() if re.search("in place: done|Cook|ack",l)][:6],errs(mk)[:3],"s",round(time.time()-t0))
