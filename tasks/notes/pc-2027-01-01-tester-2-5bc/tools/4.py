r.step="5a-2"; at=[None]
def ready(r):
    at[0]=up("LogHolder",*B_)
    if not at[0]: r.stop("no holder")
    return M.to_start(r)
def logs(r,out):
    h=BB.of(r,"ItemHolder",*B_,9)[0][0]; g.run("set %s ItemHolder.Items 3"%h,*["call %s ItemHolder.ItemsRender[%d].SetActive true"%(h,i) for i in range(3)],"wait 0.5",errors_ok=True)
def near(d,n):
    def act(r,out): g.run(BB.ALL.probe("Stand",at[0][0],at[0][1]-d,0),*S.tilt(20),"wait 1.5"); S.moment(r,out,n); show(n,"card on",BB.shows(r,BB.LOGS))
    return act
for W_,H_ in ((1920,1080),(2560,1440)):
    r.window(W_,H_); BB.clean(r); n=["holder%d-%d"%(d,H_) for d in (12,3,2)]
    out=S.film(r,"e2e-5b-holder-%d"%H_,[(1.5,logs,None),(0,near(12,n[0]),None),(0,near(3,n[1]),None),(0,near(2,n[2]),None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":ready})
    mk=S.show(r,"e2e-5b-holder-%d"%H_); S.beside(r,out,n,"the log holder's card at %d lines"%H_,tag="cards",crop=None); S.over(r,mk)
r.window(*m.BIG); show([l[:200] for l in r.said(0).splitlines() if "not found" in l][-4:])
