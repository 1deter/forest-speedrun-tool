# T-2894 1, 2, 3, real mouse and keys
Y=(248,298,350,400); BX=(80,190,1840,430); nm=lambda i: {-1:"none"}.get(int(i),order.get(int(i))) if i is not None else None
ns=[]
def see(what):
    v=L_(); n="a2-%02d"%len(ns); cr(n,BX,640); ns.append(n); show(what,"list" if v[0]=="True" else "PAGE of "+picked_(),"lit",nm(v[1]))
picked_=lambda: w.picked(r)
hov(600,Y[1]); r.real("click",0.1,600,Y[1]); g.run("wait 0.6"); show("click: page",L_(),picked_()); k_(ES,.6); show("out",L_())
hov(1700,60); hov(600,Y[1]); see("1 mouse on 2nd")
k_(E_); see("1 down"); k_(U_); k_(U_); see("1 up twice")
k_(EN,.8); show("2 ENTER: page",L_()[0],picked_()); k_(ES,.6); see("2 ESC, mouse on 2nd")
k_(EN,.8); show("2 ENTER: page",L_()[0],picked_()); hov(600,Y[2]); k_(ES,.6); see("2 mouse to the 3rd on the page, ESC"); hov(620,Y[2]+6); see("2 mouse moved on the 3rd")
k_(U_); k_(EN,.8); show("2 up, ENTER: page",L_()[0],picked_()); hov(600,Y[3]); k_(BK,.6); see("2 mouse to the 4th on the page, BACKSPACE"); hov(620,Y[3]+6); see("2 moved on the 4th")
k_(U_); see("2 up from there"); k_(F2,.8); a=PO(); k_(F2,.8); show("F2",a,"F2",PO()); see("2 F2 twice, mouse on 4th")
hov(1700,900); k_(E_); see("2 mouse off, down"); k_(F2,.8); k_(F2,.8); see("2 F2 twice, mouse off")
hov(600,Y[1]); k_(E_); see("3 mouse on 2nd, down"); hov(615,Y[1]+5); see("3 moved a little"); k_(EN,.8); show("3 ENTER: page",L_()[0],picked_()); k_(ES,.6); hov(1700,900); see("3 back, mouse off")
k_(E_); k_(EN,.8); show("3 down, ENTER: page",L_()[0],picked_()); k_(ES,.6); hov(1700,905)
show(ns); sheet("a2",ns)
