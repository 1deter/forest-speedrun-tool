import threading
t0=time.time(); mk=r.mark(); PR=o4.PREFS; num=lambda k: g.get(PR,k); e2e.to_title(r.context()); g.run("wait 1")
def dragpics(tag,x0,y,x1,key,sec=5):
    th=threading.Thread(target=lambda: r.real("drag",0.3,int(x0),int(y),int(x1),int(y),sec)); th.start(); time.sleep(1.6); o=[]
    for k in range(3):
        b_=g.run("get static:UnityEngine.Input mousePosition","get %s %s"%(PR,key),"shot e2e-%s%d"%(tag,k),errors_ok=True); o.append([" ".join(q.lines)[-60:] for q in b_[:2]]); time.sleep(0.3)
    th.join(); g.run("wait 0.6"); show(tag,o,"end",num(key)); pic(tag+"end")
o4.open_options(r,"display"); x0,_,x1,y=o4.slider(r); was=o4.fov(r); show("bar",x0,x1,y,"fov",was,"in game",e2e.in_game(g))
try:
    for w_,px,py in (("left end",x0+2,y),("middle",(x0+x1)/2,y),("top of row",x0+(x1-x0)*0.3,y-7),("bottom",x0+(x1-x0)*0.7,y+7),("right end",x1-2,y)): r.real("click",0.1,int(px),int(py)); g.run("wait 0.4"); show(w_,round((px-x0)/(x1-x0),2),num("Fov"))
    dragpics("tf",x0+10,y,x1-25,"Fov")
finally:
    g.run("set %s Fov %.3f"%(PR,was)); o4.reset_fov(r,was); show("fov after",was,o4.fov(r)); o4.shut(r); show(errs(mk),round(time.time()-t0))
