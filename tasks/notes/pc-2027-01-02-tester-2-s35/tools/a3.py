# T-2894 3, real mouse and keys, on the list; 6: clicks
w.open_runs(r); w.rows(r); ns=[]; _see=see
def see(what):
    v=L_(); n="a3-%02d"%len(ns); cr(n,BX,640); ns.append(n); show(what,"list" if v[0]=="True" else "PAGE of "+picked_(),"lit",nm(v[1]))
hov(600,Y[1]); k_(E_); see("3 mouse on 2nd, down"); hov(615,Y[1]+5); see("3 moved a little"); k_(EN,.8); show("3 ENTER: page",L_()[0],picked_()); k_(ES,.6); hov(1700,900); see("3 back, mouse off")
hov(600,Y[0]); k_(E_); see("6 mouse 1st, down"); r.real("click",0.1,600,Y[0]); g.run("wait 0.6"); show("6 click on the unlit 1st: page",L_()[0],picked_())
sheet("a3",ns); cr("a3-p",(0,0,1920,1080),800)
