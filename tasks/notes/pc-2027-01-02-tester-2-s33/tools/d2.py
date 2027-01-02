# the title: T-1970 4's steps 2 and 3, a slider by the pad, a slider clicked then left: its thumb white
o4.open_options(r,"gameplay"); hov(1500,980)
show("pointer on VOICE COUNT",nm_(hov(690,718)),"step",nm_(stp()),"step",nm_(stp()),"moved",nm_(hov(560,615)),"step",nm_(stp()),"off",nm_(hov(1500,980)),"step",nm_(stp()))
to("Voice Count"); g.run("press Take","wait 0.5"); a=ddo(); stp(); g.run("press Back","wait 0.5"); show("A",a,"B",ddo(),"Options",o4.is_open(r),"lit",nm_(lit_()),rowsv()["Voice Count"])
to("slider5"); sop(1); r.shot("d2-s"); v=slv(8)[5]; g.run("call %s SetSlider 5 0.0945 test"%OM,"wait 0.3","set static:TheForest.Utils.Input IsGamePad false",errors_ok=True); show("MUSIC by SetOption",v,"back",slv(8))
r.real("click",0.1,int(555),int(616)); hov(1500,980); r.shot("d2-c"); show("clicked MUSIC",slv(8)[5]); g.run("call %s SetSlider 5 0.0945 test"%OM,"wait 0.3")
o4.open_options(r,"controls"); show("pointer on CROUCH",nm_(hov(690,284)),"step",nm_(stp()),"moved",nm_(hov(560,500)),"step",nm_(stp()),"off",nm_(hov(1500,980)),"step",nm_(stp()))
to("Crouch mode"); f=[rowsv()["Crouch mode"]]
for _ in range(2): g.run("press Take","wait 0.6"); f.append(rowsv()["Crouch mode"])
show("CROUCH by A",f,nm_(lit_())); 
r.real("click",0.1,471,500+0); show("X after the click",slv(10)[8]); hov(1500,980); r.shot("d2-x"); show("now",slv(10))
cr("d2-a","d2-s",(0,490,960,740),600); cr("d2-b","d2-c",(0,490,960,740),600); cr("d2-d","d2-x",(0,250,960,620),600)
a=[Image.open(r.folder/(q+".jpg")) for q in ("d2-a","d2-b","d2-d")]; o=Image.new("RGB",(600,sum(i.height for i in a))); y=0
for i in a: o.paste(i,(0,y)); y+=i.height
o.save("C:/ForestCopies/s33-d2.jpg")
