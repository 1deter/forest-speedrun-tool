M=r.shared("38_hit_broken"); S=M.side(r); BB=M.built(r); W=M.A; was,r.step=r.step,"38-9"; P_=BB.ALL.probe
def near(r,out):
    f=BB.of(r,"LogHolder",*W,9); show("holders",f[:2])
    if f: g.run("set %s LogHolder.Logs 3"%f[0][0],"wait 0.5",errors_ok=True)
    for dx,dz,yaw in ((0,-1,0),(1,0,270),(0,1,180),(-1,0,90)):
        for d in (2.5,1.8):
            for t_ in (30,50):
                g.run(P_("Stand",W[0]+dx*d,W[1]+dz*d,yaw),*S.tilt(t_),"wait 0.8")
                if BB.shows(r,BB.LOGS):
                    show("card on: side",yaw,"at",d,"tilt",t_); S.moment(r,out,"holder9-%d"%H); out["ok"]=1; return
    show("no card from any side"); S.moment(r,out,"holder9-%d"%H)
for w,H in ((1920,1080),(2560,1440)):
    r.window(w,H); SID="e2e-r38-holder-%d"%H; BB.clean(r)
    out=S.film(r,SID,[(1.5,near,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":M.before(("LogHolder",W))})
    mk=S.show(r,SID); S.beside(r,out,("holder9-%d"%H,),"the log holder's card, run and replay, %d lines"%H,tag="cards",crop=None); S.over(r,mk)
    if not out.get("ok"): break
r.window(1920,1080); r.step=was
