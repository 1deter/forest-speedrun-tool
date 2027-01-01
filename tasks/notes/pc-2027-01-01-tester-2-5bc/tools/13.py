# T-1891 1: a building of the save broken in a run, then the save loaded through the title: is the run still open?
r.step="5c-1"; BB.clean(r); g.run("tp 650 95.1 -693 270","wait 1"); L0=S.nearest(r,"BuildingHealth",60); show("buildings of the save",L0[:12]); BR={}
def brk(r,out):
    h,p=L0[0]; BR["at"]=(p[0],p[2]); g.run(*BB.look_at(p[0],p[2],back=7)); BB.seen("sv-stands",p[0],p[2],9)(r,out); show("broken",BB.smash(r,p[0],p[2],within=2)); g.run("wait 6"); BB.seen("sv-gone",p[0],p[2],9)(r,out)
def load(r,out):
    mk=r.mark(); tm=lambda: g.run("get %s Elapsed"%at("runtimer","").rstrip("."),errors_ok=True)[0].lines[:1]
    a=S.number(g.run(S.elapsed(r))[0]); e2e.to_title(r.context()); e2e.load_slot(r.context(),e2e.SLOT); z=S.number(g.run(S.elapsed(r),errors_ok=True)[0]); show("clock before the title",a,"after the load",z)
    show([l.split("] ",1)[-1][:220] for l in r.said(mk).splitlines() if re.search(r"Run|run |clock|Segment",l)][:14]); p=BR["at"]; g.run(*BB.look_at(*p,back=7)); BB.seen("sv-back",*p,9)(r,out)
out=S.film(r,"e2e-5c-title",[(1.5,brk,None),(0,load,None),(0,("wait 1",),"end")],state={"hands":True}); show("said",out["said"][:3])
mk=S.show(r,"e2e-5c-title"); N=("sv-stands","sv-gone","sv-back"); BB.same(r,out,N,"a building of the save, broken, back with the load through the title"); S.beside(r,out,N,"stands, gone, back",crop=None); S.over(r,mk)
