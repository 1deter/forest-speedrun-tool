r.window(1440,1080)
def keep(s_): return {k_:s_[k_] for k_ in ("left","right","top","bottom","wh")}
import json
for q,rx in (("timer",300),("inputs",300),("ShowSpeed",150)):
    # first wholly on the screen, as a drag leaves it
    a=keep(sh_(q)); show(q,"found",a)
    for e_,fx,fy,dx,dy in (("left edge",0,0.5,-40,0),("right edge",1,0.5,30,0),("bottom edge",0.5,1,0,48)):
        x,y,k=px(q,fx,fy); x+= 1 if fx==0 else -1 if fx==1 else 0; y-= 1 if fy==1 else 0
        r.real("drag",0.1,x,y,x+dx,y+dy,0.5); b2_=keep(sh_(q)); show(q,e_,(dx,dy),b2_)
    pic("e-"+q); json.dump(b2_,open("C:/ForestCopies/mh/%s.json"%q,"w"))
show(errs(mk),round(time.time()-t0))
