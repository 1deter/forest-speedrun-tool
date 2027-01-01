o4=r.shared("41_game_options"); show("size",[g.get("static:UnityEngine.Screen",q) for q in ("width","height")]); o4.turn(r,"graphics"); nr=o4.names(r); va=lambda: {n_:o4.value(r,i) for n_,i in nr.items()}; v0=va(); fv=o4.fov(r)
f=[t[0] for t in fr("h0").texts()]; t=[q for q in f if q.text.strip().upper()==v0["Color Grading"].upper()][-1].ink; show(t); r.real("click",0.1,int(t[0]+t[2]/2),int(t[1]+t[3]/2)); g.run("wait 0.6"); o=ds("color grading")
X,Y,W,H=box_(); bx=X+W-5; OB=(X-60,Y-80,X+W+60,Y+H+60); show("box",X,Y,W,H); r.shot("h1"); cr("h1c","h1",OB,500)
if o["open"]=="True":
    dragp("h2",bx,Y+H*0.3,bx,Y+H*0.9,1.4,OB); dragp("h3",bx,Y+H*0.7,bx-200,Y+10,1.4,OB); r.real("click",0.1,int(bx),int(Y+H-6)); g.run("wait 0.4"); ds("track below"); r.shot("h4"); cr("h4c","h4",OB,500)
    show("still on the page",o4.seen(r,o4.root(r)+o4.ROOM+"Graphics"),"same values",va()==v0,"fov",o4.fov(r)==fv); K("01",0.6); show("ESC list open",anyopen(),"options",o4.is_open(r),"same",va()==v0)
    sheet("grading",["h1c","h2-hc","h2-rc","h3-hc","h3-rc","h4c"],3)
