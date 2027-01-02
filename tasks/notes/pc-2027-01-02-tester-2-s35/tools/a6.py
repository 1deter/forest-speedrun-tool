# T-2894 5: the last row and once more, the mouse resting; wheel; moved
L=18; BX2=(80,190,1840,980); ns=[]
order2=dict(enumerate(V(*["_lrows[%d].Name"%i for i in range(L)]))); nm2=lambda i: order2.get(int(i),"none")
def see(what):
    v=L_(); n="a6-%02d"%len(ns); cr(n,BX2,560); ns.append(n); show(what,"lit",nm2(v[1]),"focus",v[2],"first",V("_listFirst"))
hov(600,Y[1]); 
for _ in range(17): r.real("key",0,E_,.05); g.run("wait 0.12")
see("5 down x17, mouse on 2nd height"); k_(E_); see("5 once more")
r.real("wheel",0,"120"); g.run("wait 0.4"); see("5 wheel up"); hov(620,Y[2]+6); see("5 moved")
sheet("a6",ns)
