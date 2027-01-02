# paused again: a slider clicked and left (T-1970 3), an option list by the real keyboard (T-0700 10)
o4.shut(r); e2e.load_slot(r.context(), e2e.SLOT)
o4.open_options(r,"gameplay"); r.real("click",0.1,555,616); hov(1500,980); r.shot("d4-c"); show("clicked MUSIC",slv(8)[5],"lit",nm_(lit_())); g.run("call %s SetSlider 5 0.0945 test"%OM,"wait 0.3")
i=o4.row(r,"Voice Count"); r.real("click",0.1,690,718); g.run("wait 0.4"); show("list by a click",ddo(),cu()); K("E050"); c1=cu(); K("E048"); c2=cu(); K("E050"); K("1c",.7); show("DOWN",c1,"UP",c2,"DOWN ENTER: list",ddo(),rowsv()["Voice Count"])
r.real("click",0.1,690,718); g.run("wait 0.4"); K("E048"); K("1c",.7); show("back",rowsv()["Voice Count"]); r.real("click",0.1,690,718); g.run("wait 0.4"); K("E050"); K("01",.5); show("ESC: list",ddo(),rowsv()["Voice Count"],"Options",o4.is_open(r)); 
o4.open_options(r,"controls"); r.real("click",0.1,471,500); hov(1500,980); r.shot("d4-x"); show("clicked X",slv(10)[8],"lit",nm_(lit_())); g.run("call %s SetSlider 8 0.0721 test"%OM,"wait 0.3"); show(slv(10),rowsv()); o4.shut(r); show(o4.panels(r))
a=[Image.open(r.folder/(q+".png")).convert("RGB").crop(b_).resize((600,156)) for q,b_ in (("d4-c",(0,490,960,740)),("d4-x",(0,380,960,630)))]; o=Image.new("RGB",(600,312)); [o.paste(i,(0,156*k)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s33-d4.jpg")
