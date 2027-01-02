# T-2894 4: 1 and 2 by the bridge's pad
w.open_runs(r); w.rows(r); ns=[]; dn,up_,A,B="axis Vertical -1 0.2","axis Vertical 1 0.2","press Take","press Back"
go=lambda c,w_=.45: g.run(c,"wait %g"%w_)
def see(what):
    v=L_(); n="a4-%02d"%len(ns); cr(n,BX,640); ns.append(n); show(what,"list" if v[0]=="True" else "PAGE of "+picked_(),"lit",nm(v[1]))
hov(600,Y[1]); see("4 mouse on 2nd"); go(dn); see("4 down"); go(up_); go(up_); see("4 up twice")
go(A,.9); show("4 A: page",L_()[0],picked_()); go(B,.7); see("4 B, mouse on 2nd")
go(A,.9); hov(600,Y[2]); go(B,.7); see("4 mouse to the 3rd on the page, B"); hov(620,Y[2]+6); see("4 moved on the 3rd"); go(up_); go(A,.9); show("4 up, A: page",L_()[0],picked_()); go(B,.7); see("4 B")
sheet("a4",ns)
