# T-2296 5: the cooked one eaten at the prompt's place (2.6 m), RESTART; then the burnt start
t0=time.time(); mk=r.mark(); g.run("set player PlayerStats.Fullness 0.4"); eye_("ck-eat"); a=ful(); g.run("press Take 0.3","wait 1.5",errors_ok=True); r.shot("ck-eaten"); show("eat",a,ful(),"left on the fire",R33.foods(r,FA),"stats",stat())
R33.again(r,SC); show("RESTART after eating",R33.foods(r,FA),"fullness",ful()[0],"stats",stat()); eye_("ck-re2")
SB="e2e-s22-burnt"; R33.food_state(r,SB,prep("Burnt")); show("burnt at capture",VV["Burnt"]); eye_("bu-take"); BB.smash(r,*FA); g.run("wait 1"); show("after the break",R33.foods(r,FA)); R33.again(r,SB); show("RESTART",R33.foods(r,FA),"lit",BB.lit(r,*FA)); eye_("bu-re")
show([l[-110:] for l in r.said(mk).splitlines() if "FoodKeeper" in l],errs(mk)[:3],"s",round(time.time()-t0)); pr=[]
for n in ("ck-re","ck-eaten","ck-re2","bu-take","bu-re"): small(n,n,(int(W_*.40),int(H_*.52),int(W_*.58),int(H_*.76)),560); Image.open("C:/ForestCopies/s22-%s.jpg"%n).save(r.folder/("s-"+n+".jpg")); pr.append("s-"+n)
sheet("food1",pr,3); Image.open(r.folder/"food1.jpg").save("C:/ForestCopies/s22-food1.jpg")
