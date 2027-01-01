PR=o4.PREFS; num=lambda: round(float(g.get(PR,"Fov")),2)
fc=lambda: g.get(e2e.PLUGIN,g.mod("debugview")+"._freeCamOn")
camp=lambda: nums(g.run(CAM%"position")[0])
r.window(*m.BIG); o4.open_options(r,"display"); x0,_,x1,y=o4.slider(r); was=o4.fov(r); show("bar",x0,x1,y,"fov",was,"in game",e2e.in_game(g))
t_=[(t[0].text,[round(v) for v in t[0].ink]) for t in fr("d1a").texts() if abs(t[0].ink[1]+t[0].ink[3]/2-y)<14]; show(t_); pic("d1-open")
i=[q for q in t_ if re.match(r"^\d+(\.\d+)?$",q[0].strip())]; nx,ny=(int(i[-1][1][0]+i[-1][1][2]/2),int(i[-1][1][1]+i[-1][1][3]/2)) if i else (None,None); show("number at",nx,ny)
try:
    if nx:
        K("37",0.6); show("freecam",fc(),"options open",o4.is_open(r),cur()); pic("d1-fly")
        a=camp(); r.real("click",0.1,nx,ny); g.run("wait 0.4"); K("08",0.2); K("0b",0.2); pic("d1-click"); show("clicked and 7 0 typed: fov",num(),"freecam",fc())
        r.real("key",0,"11",0.8); show("W held: camera",a,camp())
        K("37",0.8); show("freecam",fc(),"options open",o4.is_open(r),cur()); pic("d1-off")
        r.real("click",0.1,nx,ny); g.run("wait 0.4"); K("08",0.2); K("0b",0.2); pic("d1-typing"); K("1c",0.5); show("typed 70 ENTER: fov",num()); pic("d1-typed")
finally:
    if fc()=="True": K("37",0.5)
    g.run("set %s Fov %.3f"%(PR,was)); o4.reset_fov(r,was); show("fov after",was,o4.fov(r)); o4.shut(r); show(errs(mk),round(time.time()-t0))
