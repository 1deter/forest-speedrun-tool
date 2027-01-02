# T-2296 9: a start state with the DONE food, RESTART twice
t0=time.time(); mk=r.mark()
def hang2(r):
    BB.must(r,"DryingRackLite",*FB); R33.put_on(r,FB,"DryingRack"); g.run("wait 1"); show("hung",R33.foods(r,FB)); fast(10); z=time.time()
    while time.time()-z<65:
        g.run("wait 40"); f_=R33.foods(r,FB)
        if not f_ or f_[0][1]!="Cooking": break
    fast(1); RK["done"]=R33.foods(r,FB); g.run(R33.home(r),"wait 0.5"); return []
SD="e2e-s22-rackdone"; R33.food_state(r,SD,hang2); rs("captured done"); rk("rk-dtake")
for i in (1,2): R33.again(r,SD); rs("RESTART %d"%i)
rk("rk-dre"); show(RK["done"],errs(mk)[:3],"s",round(time.time()-t0)); pr=[]
for n in ("rk-go","rk-re1","rk-dtake","rk-dre"): small(n,n,(int(W_*.42),int(H_*.38),int(W_*.58),int(H_*.75)),330); Image.open("C:/ForestCopies/s22-%s.jpg"%n).save(r.folder/("s-"+n+".jpg")); pr.append("s-"+n)
sheet("rack",pr,4); Image.open(r.folder/"rack.jpg").save("C:/ForestCopies/s22-rack.jpg")
