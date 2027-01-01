import threading
t0=time.time(); mk=r.mark(); o4=r.shared("41_game_options"); O=o4.O; PR=o4.PREFS; num=lambda k: g.get(PR,k)
def dragpics(tag,x0,y,x1,key,sec=6):
    th=threading.Thread(target=lambda: r.real("drag",0.3,int(x0),int(y),int(x1),int(y),sec)); th.start(); time.sleep(1.6); o=[]
    for k in range(3):
        b_=g.run("get static:UnityEngine.Input mousePosition","get %s %s"%(PR,key),"shot e2e-%s%d"%(tag,k),errors_ok=True); o.append([" ".join(q.lines)[-60:] for q in b_[:2]]); time.sleep(0.3)
    th.join(); g.run("wait 0.6"); show(tag,o,"end",num(key)); pic(tag+"end")
t0=time.time(); mk=r.mark(); o4.turn(r,"display"); g.run("wait 0.4"); x0,_,x1,y=o4.slider(r); show("bar",x0,x1,y); was=o4.fov(r)
try:
    dragpics("fd",x0+10,y,x1-25,"Fov")
finally:
    g.run("set %s Fov %.3f"%(PR,was)); o4.reset_fov(r,was); show("fov after",was,o4.fov(r)); o4.shut(r); show("volume",num("Volume"),"fov",num("Fov"),errs(mk),round(time.time()-t0))
