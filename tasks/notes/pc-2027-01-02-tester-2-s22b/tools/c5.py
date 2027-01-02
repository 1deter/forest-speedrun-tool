# T-2296 9 went on: RESTART from done to raw; a start state with the DONE food, RESTART twice
t0=time.time(); mk=r.mark(); R33.again(r,SR); show("RESTART: raw again",R33.foods(r,FB)); rk("rk-re")
def hang2(r):
    BB.must(r,"DryingRackLite",*FB); R33.put_on(r,FB,"DryingRack"); fast(20); z=time.time()
    while time.time()-z<40 and R33.foods(r,FB)[0][1]=="Cooking": g.run("wait 20")
    fast(1); RK["done"]=R33.foods(r,FB); g.run(R33.home(r),"wait 0.5"); return []
SD="e2e-s22-rackdone"; R33.food_state(r,SD,hang2); show("done at the capture",RK["done"],"now",R33.foods(r,FB)); rk("rk-dtake")
for i in (1,2): R33.again(r,SD); show("RESTART",i,R33.foods(r,FB),[tuple(v[1]) for v in BB.of(r,"Cook",*FB)])
rk("rk-dre"); show([l[-130:] for l in r.said(mk).splitlines() if "FoodKeeper" in l],errs(mk)[:3],"s",round(time.time()-t0)); pr=[]
for n in ("rk-raw","rk-done","rk-re","rk-dtake","rk-dre"): small(n,n,(int(W_*.3),int(H_*.3),int(W_*.7),int(H_*.75)),420); Image.open("C:/ForestCopies/s22-%s.jpg"%n).save(r.folder/("s-"+n+".jpg")); pr.append("s-"+n)
sheet("rack",pr,3); Image.open(r.folder/"rack.jpg").save("C:/ForestCopies/s22-rack.jpg")
