def keep(s_): return {k_:s_[k_] for k_ in ("left","right","top","bottom","wh")}
for q in PG:
    for e_,fx,fy,dx,dy in (("left edge",0,0.5,-40,0),("right edge",1,0.5,30,0),("bottom edge",0.5,1,0,48)):
        x,y,k=px(q,fx,fy); x+= 1 if fx==0 else -1 if fx==1 else 0; y-= 1 if fy==1 else 0
        a=keep(sh_(q)); r.real("drag",0.1,x,y,x+dx,y+dy,0.6); g.run("wait 0.3"); show(q,e_,(dx,dy),"before",a,"after",keep(sh_(q)))
    pic("s7-"+q)
show(errs(mk),round(time.time()-t0))
