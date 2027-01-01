import threading
def held(x,y,dx,dy,q):
    """button held while the mouse goes by dx,dy; the place read while still held, then after the release"""
    th=threading.Thread(target=lambda: r.real("drag",0.1,int(x),int(y),int(x+dx),int(y+dy),2.5)); th.start(); th.join(); g.run("wait 0.3"); return sh_(q)
r.window(1440,1080)
for q in PG: h.to(r,q); pic("s7-0-"+q) if q=="timer" else None
def keep(s_): return {k_:s_[k_] for k_ in ("left","right","top","bottom","wh")}
for q,dx,dy in (("timer",-320,60),("inputs",-250,-120),("ShowSpeed",-200,-60)):
    x,y,k=px(q); show(q,"before",keep(sh_(q))); show(q,"moved",(dx,dy),keep(held(x,y,dx,dy,q)))
show(errs(mk),round(time.time()-t0))
