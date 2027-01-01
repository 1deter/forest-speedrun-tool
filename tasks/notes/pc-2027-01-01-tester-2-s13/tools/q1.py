w17.online(r); i=find("a1","Aa filler 05"); r.real("click",0.1,int(i[0]+40),int(i[1]+i[3]/2)); g.run("wait 0.8"); field("a2"); typ(FIL); show("typed",CF_()); K("3c",0.6)
show(L.do(r,"spot "+n,1,2)); show("right after",CF_()); K("3c",1); see("A other picked",n)
# the spot picked already: new letters, F2, the command once more
field("b1"); typ(FIL); show("typed",CF_()); pic("b1t"); K("3c",0.6); show(L.do(r,"spot "+n,1,2)); K("3c",1); see("B same picked",n)
# typing afterwards: letters taken, ESC puts back, a click on a row keeps them
field("c1"); typ(FIL); show("letters taken",CF_()); K("01",0.6); show("after ESC",CF_(),"menu open",G("hud","PanelOpen") if False else bool(find("c1m","ONLINE")))
field("c2"); typ(FIL); i=find("c3","Aa filler 07"); r.real("click",0.1,int(i[0]+40),int(i[1]+i[3]/2)); g.run("wait 0.8"); show("row clicked",CF_()); onpage("c"); pic("c3p")
show("errs",errs(mk),round(time.time()-t0))
