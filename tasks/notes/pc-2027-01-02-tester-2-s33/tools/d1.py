# T-0700 8 in play; T-2199 7 once more with a step after the line; T-1970 4 and T-0996 at the title
o4.shut(r); shut(); f0=[G("mainwindow","PanelOpen"),OPEN(),anyopen()]; mk=r.mark()
for k in ("press Take","press Back","axis Vertical -1 0.2"): g.run(k,"wait 0.5")
show("closed, in play",f0,[G("mainwindow","PanelOpen"),OPEN(),anyopen()],o4.panels(r),[q[:150] for q in r.said(mk).splitlines() if "Bridge" not in q and "Perf" not in q][:4])
ent("hud speed off"); shut(); o4.open_options(r,"gameplay"); hov(1500,980); to("Voice Count"); K("35"); L.put(r,"hud speed off"); r.real("key",0,"1c",1.8); g.run("wait 0.4"); show("line",OPEN(),"list",ddo(),rowsv().get("Voice Count")); stp(); stp(1); n_=nm_(lit_()); K("1c",.6); show("after the line, a step, on",n_,"ENTER: list",ddo(),"value",rowsv().get("Voice Count")); g.run("press Back","wait 0.4") if ddo()=="True" else None; o4.shut(r)
o4.title(r); show("in game",e2e.in_game(g))
for p_ in ("gameplay","controls"):
    o4.open_options(r,p_); hov(1500,980); w_=[stp() for _ in range(8)]; show(p_,"lit",[nm_(v) for v in w_]); r.shot("d1-"+p_); sm("d1-"+p_,None,620)
g.run("wait 0.3"); show("controls rows",rowsv())
