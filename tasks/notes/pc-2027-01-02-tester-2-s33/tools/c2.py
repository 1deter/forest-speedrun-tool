# T-2199 9 over our own menu, then Edit HUD's list by real keys
shut(); o4.shut(r); m.typed(r,"open practice"); stt=lambda:[p.field(r,"_selected.Id"),p.field(r,"_view"),p.field(r,"_listFirst"),G("mainwindow","PanelOpen")]
s0=stt(); L.open_line(r); L.put(r,"hud speed"); l0=L.state(r)
for k in ("axis Vertical -1 0.2","axis Vertical -1 0.2","axis Vertical 1 0.2","press Take"): g.run(k,"wait 0.4")
show("PRACTICE behind same",s0==stt(),s0,"line",OPEN(),l0==L.state(r)); r.shot("c2-a"); 
g.run("press Back","wait 0.6"); show("B: line",OPEN(),"menu",stt()==s0); r.shot("c2-b"); g.run("press Back","wait 0.8"); show("B again: menu",G("mainwindow","PanelOpen")); shut()
h=P.load_file(e2e.ROOT/"tests"/"rounds"/"47_edit_hud.py","r47h"); hl=h.lib(r); hl.to(r,"list"); r.shot("c2-e"); show(h.state(r),hl.hud(r,"_page"))
for n_ in ("c2-a","c2-b","c2-e"): sm(n_,None,620)
sheet("c2",[]) if 0 else None
a=[Image.open("C:/ForestCopies/s32-%s.jpg"%n_) for n_ in ("c2-a","c2-b","c2-e")]; o=Image.new("RGB",(1240,a[0].height*2)); [o.paste(i,(k%2*620,k//2*a[0].height)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s33-c2.jpg")
