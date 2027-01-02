# T-0700 1 to 5 and 9 with the run file alone, at the title; the pad by `axis Vertical`, `press Take`, `press Back`
import re,time
from PIL import Image
g=r.g; m=r.shared("pages"); w=r.shared("01_run_menus"); r.window(*m.BIG)
V=lambda *f: w.many(r,*f); FO=lambda: V("_nav.OnList","_nav.Focus","_nav.RulesOpen","_nav.WarnOpen","_ddDiff.IsOpen","_listFirst"); PO=lambda: g.get(e2e.PLUGIN,g.mod("mainwindow")+".PanelOpen")
def go(*l,w_=.35): g.run(*l,"wait %g"%w_)
def said_(k): return [q.split("] ",1)[-1][:110] for q in r.said(k).splitlines() if "Runs tab" in q or "Pad" in q or "Exception" in q or "[Error" in q]
dn,up_,A,B="axis Vertical -1 0.2","axis Vertical 1 0.2","press Take","press Back"
w.undo_all(r); w.open_runs(r); order={v:k for k,v in w.rows(r).items()}; r.real("hover",0,*w.at(r,500,-40)); g.run("set %s 0"%w.path(r,"_nav.Focus"),"wait 0.3"); show(order)
mk=r.mark(); o=[FO()[1]]
for _ in range(3): go(dn); o.append(FO()[1])
r.shot("e1-1"); show("1 three down",o); go(up_); go(up_); go(up_); g.run("axis Vertical -1 1.5"); o=[]
for _ in range(12): o.append(FO()[1]); g.run("wait 0.08")
show("1 held 1.5 s",o); foc=FO()[1]
go(A,w_=1); show("2 A",FO(),w.picked(r),order.get(int(foc)),said_(mk)); r.shot("e1-2")
mk=r.mark(); go(B,w_=.6); show("3 B",FO(),"overlay",PO(),"was",foc); go(B,w_=1); show("3 B again: overlay",PO(),said_(mk)); r.shot("e1-3")
w.open_runs(r); w.page(r,"zz-any"); f=m.take(r,"e1-p",1); t_={t[0].text.strip():t[0].ink for t in f.texts()}; show(list(t_)[:40])
q=t_.get("RULES"); show("RULES at",q)
for how in (A,B):
    r.real("click",0.1,int(q[0]+q[2]/2),int(q[1]+q[3]/2)); g.run("wait 0.5"); a=FO(); r.shot("e1-4"); go(how,w_=.6); show("4 RULES",a[2],how,FO()[:3],"overlay",PO())
dv=lambda: V("_ddDiff._value.text","_ddDiff.IsOpen","_ddDiff._pick.Cursor")
d0=dv(); r.real("click",0.1,*w.at(r,*w.middle(r,"_ddDiff._rowRect"))); g.run("wait 0.4"); a=dv(); go(dn); b=dv(); go(up_); c=dv(); go(dn); r.shot("e1-5"); go(A,w_=.6); d=dv(); show("5 list",d0,a,"down",b,"up",c,"down, A",d,FO()[0])
r.real("click",0.1,*w.at(r,*w.middle(r,"_ddDiff._rowRect"))); g.run("wait 0.4"); go(dn); go(B,w_=.6); show("5 B",dv(),"page",FO()[0],"overlay",PO())
go(B); show("list",FO()); UI=e2e.PLUGIN+" OverlayPlugin._host.UiVisible"; h0=FO(); go("set %s false"%UI); [go(k) for k in (dn,A,B)]; h1=FO(); r.shot("e1-9"); go("set %s true"%UI); show("9 hidden",h0,h1,"shown",FO(),PO()); r.shot("e1-9b")
a=[Image.open(r.folder/(n+".png")).convert("RGB").resize((560,315)) for n in ("e1-1","e1-2","e1-3","e1-4","e1-5","e1-9","e1-9b")]; o=Image.new("RGB",(1120,1260)); [o.paste(i,(k%2*560,k//2*315)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s33-e1.jpg")
