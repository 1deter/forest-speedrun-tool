# T-1213: a noose sprung, two logs out of a holder, a wall's blueprint filled log by log
r.step="5b-3"; BB.clean(r); N_,H_,W_={},{},{}
def ready(r):
    N_["at"]=up("TrapRope",636,-711); H_["at"]=up("LogHolder",*B_); h=BB.of(r,"ItemHolder",*B_,9)[0][0]
    g.run("set %s ItemHolder.Items 4"%h,*["call %s ItemHolder.ItemsRender[%d].SetActive true"%(h,i) for i in range(4)],"wait 0.5",errors_ok=True); show(N_,H_,"traps",BB.of(r,"trapTrigger",*(N_["at"] or (636,-711)),9)); return M.to_start(r)
def see(n,at,back=7): return lambda r,out:(g.run(*BB.look_at(*at["at"],back=back)),BB.seen(n,*at["at"],7)(r,out))
def spring(r,out): out["sprung"]=BB.call(r,"trapTrigger",*N_["at"],"SprungTrap",within=9); g.run("wait 2.5")
def logs(r,out):
    h=BB.of(r,"ItemHolder",*B_,9)[0][0]; p=H_["at"]; n=[]
    for i in range(2):
        g.run(BB.ALL.probe("Stand",p[0],p[1]-2.5,0),*S.tilt(20),"wait 1","press Take","wait 1.2"); n.append(g.run("get %s ItemHolder.Items"%h)[0].lines[0][-22:])
    show("logs in the holder",n)
def wall(r,out):
    was={q[1:] for q in ghosts()}; BB.put(r,"Wall",618,-711,back=9,finish=False); q=[q for q in ghosts() if q[1:] not in was]
    if not q: show("no wall blueprint"); return
    h=q[0][0]; W_["at"]=q[0][2:]; see("wall-0",W_)(r,out)
    for i in range(1,4): g.run("call %s Craft_Structure.AddIngrendient_Actual 0 true null"%h,"wait 1",errors_ok=True); BB.seen("wall-%d"%i,*W_["at"],7)(r,out)
out=S.film(r,"e2e-5b-traps",[(1.5,see("noose-set",N_),None),(0,spring,None),(0,see("noose-sprung",N_),None),(0,see("holder-4",H_),None),(0,logs,None),(0,see("holder-2",H_),None),(0,wall,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":ready})
N=["noose-set","noose-sprung","holder-4","holder-2"]+["wall-%d"%i for i in range(4)]; N=[n for n in N if n in out["lists"]]; show("sprung",out.get("sprung"),[(x_,y_,BB.changed(r,x_,y_)) for x_,y_ in zip(N,N[1:]) if x_[:4]==y_[:4]])
L_=[BB.drawn(r,"live-a%d"%i,*q["at"],7) for i,q in enumerate((N_,H_,W_)) if q.get("at")]
mk=S.show(r,"e2e-5b-traps"); BB.same(r,out,N,"noose, holder, wall log by log"); S.beside(r,out,N,"each change at its moment",crop=None); S.over(r,mk)
K_=[BB.drawn(r,"live-b%d"%i,*q["at"],7) for i,q in enumerate((N_,H_,W_)) if q.get("at")]
show("after ESC against before WATCH",[[(d[0],d[1].root[:30],d[1].mesh) for d in BB.ALL.differences(p,q) if d[0] in BB.WRONG and BB.MADE.search(d[1].root)][:5] for p,q in zip(L_,K_)])
