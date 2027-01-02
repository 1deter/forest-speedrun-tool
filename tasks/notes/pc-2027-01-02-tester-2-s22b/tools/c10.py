# T-2296 5: eaten with Take held 1.2 s (the key asks to be held), RESTART
mk=r.mark(); R33.again(r,SC); g.run("set player PlayerStats.Fullness 0.4"); eye_("ck-eat"); a=ful(); r.shot("ck-eat"); g.run("press Take 1.2","wait 2",errors_ok=True); r.shot("ck-eaten"); show("eat",a,ful(),"left on the fire",R33.foods(r,FA),"stats",stat())
R33.again(r,SC); show("RESTART after eating",R33.foods(r,FA),"fullness",ful()[0],"stats",stat()); eye_("ck-re2")
show([l[-110:] for l in r.said(mk).splitlines() if "FoodKeeper" in l],errs(mk)[:3]); pr=[]
for n in ("ck-eat","ck-eaten","ck-re2"): small(n,n,(int(W_*.40),int(H_*.52),int(W_*.58),int(H_*.76)),400); Image.open("C:/ForestCopies/s22-%s.jpg"%n).save(r.folder/("s-"+n+".jpg")); pr.append("s-"+n)
sheet("food2",pr,3); Image.open(r.folder/"food2.jpg").save("C:/ForestCopies/s22-food2.jpg")
