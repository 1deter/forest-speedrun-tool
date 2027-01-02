# T-2888 2: dried a second time, RESTART; then RESTART while raw
t0=time.time(); mk=r.mark(); dry(); rs("dried again"); R33.again(r,SR); rs("RESTART 2"); g.run("wait 4"); rs("4 s on"); R33.again(r,SR); rs("RESTART 3, was raw"); keeper(mk)
pr=[]
for n in ("rk-raw","rk-done","rk-re1"): small(n,n,(int(W_*.3),int(H_*.3),int(W_*.7),int(H_*.75)),420); Image.open("C:/ForestCopies/s25-%s.jpg"%n).save(r.folder/("s-"+n+".jpg")); pr.append("s-"+n)
sheet("rack",pr,3); Image.open(r.folder/"rack.jpg").save("C:/ForestCopies/s25-rack.jpg"); show("s",round(time.time()-t0))
