CB=(1210,455,1725,775); r.real("wheel",0.05,30,120,0.012); X,Y,W,H=box_(); bx=X+W-5; show("bar x",bx,"y",Y,Y+H,EVN())
dragp("d1",bx,Y+12,bx,Y+190,2,CB)                      # down on the thumb
t_=lambda: int(S.value(g.run("get "+DD+"_pick.Window.First")[0]))
th_=Y+(H-26)*t_()/772+13
dragp("d2",bx,th_,bx-250,Y+60,2,CB)                    # up, the pointer beside the bar
r.real("click",0.1,int(bx),int(Y+H-20)); g.run("wait 0.4"); ds("track below"); r.shot("d3"); cr("d3c","d3",CB,500)
r.real("click",0.1,int(bx),int(Y+50)); g.run("wait 0.4"); ds("track above"); r.shot("d4"); cr("d4c","d4",CB,500)
show("picked so far",EVN()); sheet("drag",["d1-hc","d1-rc","d2-hc","d2-rc","d3c","d4c"])
f_=t_(); it=S.value(g.run("call "+DD+"_pick.ItemAt 4")[0]); show("row 4 is",it, S.value(g.run("get "+DD+"_text[%s].text"%re.findall(r"\d+",str(it))[-1])[0]))
r.real("click",0.1,int(X+120),int(Y+H/8*4.5)); g.run("wait 0.6"); show("after row click open",anyopen(),EVN()); pic("d5"); cr("d5c","d5",(1100,300,1920,1060),600)
