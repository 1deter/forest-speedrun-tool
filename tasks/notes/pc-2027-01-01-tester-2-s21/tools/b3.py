o4=r.shared("41_game_options"); sz=lambda: [g.get("static:UnityEngine.Screen",q) for q in ("width","height","fullScreen")]
show("options",o4.is_open(r),"size",sz()); ri=o4.row(r,"Resolution"); show("value",o4.value(r,ri),"items",o4.items(r,ri),"fov",o4.fov(r))
for pg in ("display","graphics","gameplay"):
    o4.turn(r,pg); show(pg,{n_:(o4.value(r,i),len(o4.items(r,i))) for n_,i in o4.names(r).items()})
o4.turn(r,"display"); r.shot("o4"); cr("o4c","o4",(0,0)+Image.open(r.folder/"o4.png").size,1100)
