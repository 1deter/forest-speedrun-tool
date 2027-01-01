# 4: DOWN twice, the bar to the end, ENTER
clk("e5","GOLD KEYCARD: RED ELEVATOR"); K("e050",0.3); K("e050",0.3); o=ds("down twice"); show("lit",lit(o)); X,Y,W,H=box_(); bx=X+W-5
th_=Y+(H-26)*int(o["First"])/772+13; dragp("e6",bx,th_,bx,Y+H-3,1.2,CB); o=ds("at the end"); show("lit",lit(o)); K("1c",0.6); show("ENTER picked",EVN(),"open",anyopen()); pic("e7"); cr("e7c","e7",CB,500)
sheet("step34",["e1c","e2c","e3c","e4c","e6-rc","e7c"])

# 5: a press beside, ESC
nv=nm_=EVN(); v=[t for t in texts("e8t")]; i=v.index("Split name"); lab=v[i-1]; show("value",lab); clk("e8",lab); show("open",anyopen()); i=find("e9","Order",last=False); r.real("click",0.1,1000,930); g.run("wait 0.5"); show("beside: open",anyopen(),EVN()); pic("e9p")
clk("e10",lab); show("open",anyopen()); K("01",0.6); show("ESC: open",anyopen(),EVN()); pic("e11"); cr("e11c","e11",(1100,300,1920,1060),600)
