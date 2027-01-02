# T-2888 3: dried once more, taken off and eaten; RESTART: back, raw (step 5 too)
mk=r.mark(); g.run("set player PlayerStats.Fullness 0.4"); fine(); rk("rk-eat"); ful=lambda:[S.value(v) for v in g.run("get player PlayerStats.Fullness","get player PlayerStats.Health")]
a=ful(); g.run("press Take 0.3","wait 2",errors_ok=True); show("Take",a,ful(),"left",R33.foods(r,FB)); r.shot("rk-eaten"); R33.again(r,SR); rs("RESTART after eating"); rk("rk-re2"); show(errs(mk)[:3]); pr=[]
for n in ("rk-raw","rk-done","rk-re1","rk-eat","rk-eaten","rk-re2"): small(n,n,(int(W_*.3),int(H_*.3),int(W_*.7),int(H_*.75)),400); Image.open("C:/ForestCopies/s25-%s.jpg"%n).save(r.folder/("s-"+n+".jpg")); pr.append("s-"+n)
sheet("rack",pr,3); Image.open(r.folder/"rack.jpg").save("C:/ForestCopies/s25-rack.jpg")
