# T-2199 9: the line over the game's Options and over our PRACTICE page; up, down, A, B of the pad
o4.open_options(r,"gameplay"); to("Crouch") if 0 else to("Show Hud") if "Show Hud" in rowsv() and 0 else to("Voice Count"); a=(nm_(lit_()),rowsv(),slv(8))
L.open_line(r); show("line",OPEN()); L.put(r,"hud speed"); la=L.state(r)
for d_ in (-1,-1,1): g.run("axis Vertical %d 0.2"%d_,"wait 0.4")
r.shot("c1-o"); g.run("press Take","wait 0.6"); c=(nm_(lit_()),rowsv(),slv(8)); show("Options behind",a[0],c[0],"same values",a[1:]==c[1:],"list",ddo(),"line",OPEN(),la,L.state(r))
if OPEN()!="True": L.open_line(r)
mk=r.mark(); g.run("press Back","wait 0.8"); show("B: line",OPEN(),"Options",o4.is_open(r),"panels",o4.panels(r),"lit",nm_(lit_())); r.shot("c1-o2"); show([q[:160] for q in r.said(mk).splitlines() if "Bridge" not in q][:5]); o4.shut(r)
sm("c1-o",(0,0,1,1),620); sm("c1-o2",(0,0,1,1),620)
m.typed(r,"open practice"); stt=lambda:[p.field(r,"_selected.Id"),p.field(r,"_view"),p.field(r,"_listFirst"),G("mainwindow","PanelOpen")]
s0=stt(); L.open_line(r); L.put(r,"hud speed")
for k in ("axis Vertical -1 0.2","axis Vertical -1 0.2","press Take"): g.run(k,"wait 0.4")
show("PRACTICE behind",s0,stt(),"line",OPEN()); 
if OPEN()!="True": L.open_line(r)
g.run("press Back","wait 0.6"); show("B: line",OPEN(),stt()); g.run("tab close","wait 0.3",errors_ok=True)
h=P.load_file(e2e.ROOT/"tests"/"rounds"/"47_edit_hud.py","r47h"); h.lib(r).to(r,"list"); r.shot("c1-e"); sm("c1-e",(0,0,1,1),800); show(h.state(r))
