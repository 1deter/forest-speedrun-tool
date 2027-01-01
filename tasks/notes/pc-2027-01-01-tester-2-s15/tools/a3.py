# in the cave: Fullbright ticked by a click, its slider dragged by the mouse
g.run("tab close","wait 1"); sh("a3-off"); V.page(r,V.WORLD); i=find("a3p","Fullbright"); show("level",vg("_brightLevel"),vg("_brightOn"))
yy=int(i[1]+i[3]/2); r.real("click",0.1,596,yy); g.run("wait 0.5"); show("ticked",vg("_brightOn"))
for k,(x0,x1) in enumerate(((455,385),(385,500))):
    r.real("drag",0.1,x0,yy,x1,yy,0.6); g.run("wait 0.4"); pic("a3-page%d"%k); show("level",vg("_brightLevel")); g.run("tab close","wait 0.8"); sh("a3-cave%d"%k); V.page(r,V.WORLD)
i=find("a3q","Fullbright"); r.real("click",0.1,596,int(i[1]+i[3]/2)); g.run("wait 0.5"); show("off",vg("_brightOn")); g.run("call %s 60"%vp("SetBright"),errors_ok=True); end()
