# T-2296 9: the raw spot's food run to done, THEN a start state taken with it standing there; RESTART twice
t0=time.time(); mk=r.mark(); BB.clean(r); R33.again(r,SR); rs("raw"); fast(10); z=time.time()
while time.time()-z<65:
    g.run("wait 40"); f_=R33.foods(r,FB)
    if not f_ or f_[0][1]!="Cooking": break
fast(1); rs("done"); r.shared("05_clock_start").make_state(r,"e2e-s22-rackdone2",(F.X,x.calm(r),F.Z),hands=True,prepare=lambda r:[],start="manual"); rs("captured done"); rk("rk-dtake")
for i in (1,2): R33.again(r,"e2e-s22-rackdone2"); rs("RESTART %d"%i)
rk("rk-dre"); show(errs(mk)[:3],"s",round(time.time()-t0)); pr=[]
for n in ("rk-go","rk-re1","rk-dtake","rk-dre"): small(n,n,(int(W_*.42),int(H_*.38),int(W_*.58),int(H_*.75)),330); Image.open("C:/ForestCopies/s22-%s.jpg"%n).save(r.folder/("s-"+n+".jpg")); pr.append("s-"+n)
sheet("rack",pr,4); Image.open(r.folder/"rack.jpg").save("C:/ForestCopies/s22-rack.jpg")
