# X back; the slider by the pad at the title, looked at closer
g.run("call %s SetSlider 8 0.0721 test"%OM,"wait 0.3"); show("X back",slv(10)[8:10])
o4.open_options(r,"gameplay"); hov(1500,980); to("slider5")
for k in (1,1,-1): sop(k); show(k,slv(8)[5],"lit",lit_(),ln("get static:TheForest.Utils.Input IsGamePad","get static:UICamera hoveredObject","get static:UICamera currentScheme"))
r.shot("d2-s"); g.run("call %s SetSlider 5 0.0945 test"%OM,"wait 0.3","set static:TheForest.Utils.Input IsGamePad false",errors_ok=True); show("back",slv(10))
a=[]
for q,b_ in (("d2-s",(0,490,960,740)),("d2-c",(0,490,960,740)),("d2-x",(0,250,960,620))): a.append(Image.open(r.folder/(q+".png")).convert("RGB").crop(b_)); a[-1]=a[-1].resize((600,int(a[-1].height*600/960)))
o=Image.new("RGB",(600,sum(i.height for i in a))); y=0
for i in a: o.paste(i,(0,y)); y+=i.height
o.save("C:/ForestCopies/s33-d2.jpg")
