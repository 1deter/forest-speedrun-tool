lp.calm(r); d.walk_in(r); d.through(r); g.run("wait 3"); h_=lp.here(r); show("cave",h_,g.get(lp.ME,"IsInCaves")); sh("a5-off")
V.page(r,V.WORLD); i=find("a5p","Fullbright"); yy=int(i[1]+i[3]/2); r.real("click",0.1,596,yy); g.run("wait 0.3")
for k,x1 in enumerate((385,500)):
    r.real("drag",0.1,440 if k==0 else 387,yy,x1,yy,0.5); g.run("wait 0.3"); show("level",vg("_brightLevel"),vg("_brightOn")); g.run("tab close","wait 0.8"); sh("a5-%d"%k); V.page(r,V.WORLD); g.run("wait 0.2")
i=find("a5q","Fullbright"); r.real("click",0.1,596,int(i[1]+i[3]/2)); g.run("wait 0.3","tab close","wait 0.8"); show("on",vg("_brightOn")); sh("a5-back")
crop("a5",["a5-off","a5-0","a5-1","a5-back"],None,2,1000); end()
