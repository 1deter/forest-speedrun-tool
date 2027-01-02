# the helpers, the list and its rows
import re,time
from PIL import Image
g=r.g; m=r.shared("pages"); w=r.shared("01_run_menus"); r.window(*m.BIG)
V=lambda *f: w.many(r,*f); PO=lambda: g.get(e2e.PLUGIN,g.mod("mainwindow")+".PanelOpen")
E_,U_,BK,EN,ES,F2="E050","E048","0e","1c","01","3c"
def k_(c,w_=.35): r.real("key",0,c,.08); g.run("wait %g"%w_)
def hov(x,y): r.real("hover",0,int(x),int(y)); g.run("wait 0.35")
def cr(n,b=(0,150,1920,620),W=640):
    r.shot(n); i=Image.open(r.folder/(n+".png")).convert("RGB").crop(b); i.resize((W,int(i.height*W/i.width))).save("C:/ForestCopies/s35-%s.jpg"%n,quality=80); return i
def sheet(n,ns,cols=2):
    a=[Image.open("C:/ForestCopies/s35-%s.jpg"%q) for q in ns]; W,H=a[0].size; o=Image.new("RGB",(W*cols,H*((len(a)+cols-1)//cols))); [o.paste(i,(k%cols*W,k//cols*H)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s35-%s.jpg"%n,quality=80)
L_=lambda: V("_nav.OnList","_nav.Lit","_nav.Focus")
w.undo_all(r); w.open_runs(r); order={v:k for k,v in w.rows(r).items()}; show(order, V(*["_lrows[%d].Top"%i for i in range(5)]),V("_lrows.Length","_listFirst"))
hov(1700,60); show(L_(),PO()); cr("a1",(0,0,1920,1080),960)
