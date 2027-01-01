import threading
t0=time.time(); mk=r.mark(); o4=r.shared("41_game_options"); O=o4.O; PR=o4.PREFS; num=lambda k: g.get(PR,k)
def dragpics(tag,x0,y,x1,key,sec=6):
    th=threading.Thread(target=lambda: r.real("drag",0.3,int(x0),int(y),int(x1),int(y),sec)); th.start(); time.sleep(1.6); o=[]
    for k in range(3):
        b_=g.run("get static:UnityEngine.Input mousePosition","get %s %s"%(PR,key),"shot e2e-%s%d"%(tag,k),errors_ok=True); o.append([" ".join(q.lines)[-60:] for q in b_[:2]]); time.sleep(0.3)
    th.join(); g.run("wait 0.6"); show(tag,o,"end",num(key)); pic(tag+"end")
was=num("Volume"); show("volume before",was)
try:
    dragpics("vd",651,563,520,"Volume"); 
    r.real("click",0.3,702,563,"left",0.1); g.run("wait 0.3"); [r.real("key",0.1,c,0.05) for c in ("05","0b","1c")]; g.run("wait 0.5"); show("typed 40:",num("Volume")); pic("vt")
finally:
    r.real("click",0.3,702,563,"left",0.1); g.run("wait 0.3"); [r.real("key",0.1,c,0.05) for c in ("02","0b","0b","1c")]; g.run("wait 0.5"); show("volume after",num("Volume"))
