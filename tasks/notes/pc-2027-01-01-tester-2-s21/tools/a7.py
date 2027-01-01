CB=(1210,455,1725,775); CP=w16.SPLITS if "w16" in dir() else None
def nm(i): return S.value(g.run("get "+DD+"_text[%s].text"%i)[0])
def rows(): 
    f=int(S.value(g.run("get "+DD+"_pick.Window.First")[0])); return f
def lit(o): return None if o["Cursor"] is None else nm(S.value(g.run("call "+DD+"_pick.ItemOfRow "+o["Cursor"])[0]).split("returned ")[-1])
# 3: open again, move onto a row, hold, one notch
clk("e0","PASSENGERS FOUND: 28"); X,Y,W,H=box_(); px,py=int(X+150),int(Y+H/8*3.5); r.real("glide",0.1,px,py,0.6); g.run("wait 0.3"); o=ds("moved on"); show("lit",lit(o)); r.shot("e1"); cr("e1c","e1",CB,500)
r.real("wheel",0.1,1,-120,0.05); g.run("wait 0.3"); o=ds("one notch"); show("lit",lit(o),"row under the pointer",o["First"],"+3 =",int(o["First"])+3,"cursor",o["Cursor"]); r.shot("e2"); cr("e2c","e2",CB,500)
r.real("wheel",0.1,3,-120,0.15); g.run("wait 0.3"); o=ds("three more"); L_=lit(o); show("lit",L_); r.shot("e3"); cr("e3c","e3",CB,500); K("1c",0.6); show("ENTER picked",EVN(),"open",anyopen()); r.shot("e4"); cr("e4c","e4",CB,500)
