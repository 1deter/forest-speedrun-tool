# T-2199: the item off again; 7's end (the next ENTER is the row's); CLEAR TIMES' box, RESET ALL KEYS' question, the switch box without the line
h=P.load_file(e2e.ROOT/"tests"/"rounds"/"47_edit_hud.py","r47h"); hl=h.lib(r)
i=find("c6-r","remove"); r.real("click",0.1,int(i[0]+i[2]/2),int(i[1]+i[3]/2)); g.run("wait 0.6"); show("after REMOVE: an Aloe left",any("aloe" in v.lower() for v in texts("c6-r2"))); hl.close(r); shut()
o4.open_options(r,"gameplay"); hov(1500,980); to("Voice Count"); K("35"); show("/ line",OPEN()); L.put(r,"hud speed"); mk=r.mark(); r.real("key",0,"1c",1.8); g.run("wait 0.5")
show("held ENTER: line",OPEN(),"lit",nm_(lit_()),"list",ddo(),rowsv()["Voice Count"],"speed ran",[q[30:150] for q in r.said(mk).splitlines() if "peed" in q and "Bridge" not in q][:2])
K("1c",.6); show("next ENTER: list",ddo()); r.shot("c6-o"); g.run("press Back","wait 0.4"); show("list",ddo(),rowsv()["Voice Count"]); o4.shut(r); ent("hud speed"); shut()
m.typed(r,"open practice"); show(stt_:=p.field(r,"_selected.Id")); clk("c6-c","CLEAR TIMES"); show("box",p.box(r)); K("01",.6); show("ESC",p.box(r),G("mainwindow","PanelOpen"),"times",[v for v in texts("c6-c1") if "attempt" in v.lower()])
clk("c6-d","CLEAR TIMES"); show("box",p.box(r)); K("1c",.9); show("ENTER",p.box(r),G("mainwindow","PanelOpen"),"times",[v for v in texts("c6-c2") if "attempt" in v.lower() or "no times" in v.lower()])
shut(); ent("tool run"); r.shot("c6-t"); sm("c6-t",None,900); show("switch box",[v for v in texts("c6-t1")][-14:]); K("01",.6); show("ESC",[v for v in texts("c6-t2")][-6:],"menu",G("mainwindow","PanelOpen")); shut()
