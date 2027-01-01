m.typed(r,"open settings game"); f=fr("j0"); q=[t[0].ink for t in f.texts() if t[0].text.strip().upper()=="ITEM CAPS"][-1]; bx=[w_[0] for w_ in [(t[0].ink,) for t in f.texts()]]
x0=q[0]; r.shot("j0"); W,H=Image.open(r.folder/"j0.png").size; show(q)
# the tick box stands at the right end of the heading's row
a=Image.open(r.folder/"j0.png").convert("L"); y=int(q[1]+q[3]/2)
r.real("click",0.1,int(0.4395*W),y); g.run("wait 0.5"); i=find("j1","Item",part=True); r.real("click",0.1,int(i[0]+i[2]/2),int(i[1]+i[3]/2)); g.run("wait 0.6"); o=ds("items"); pic("j2")
K("1e",0.3) if o["open"]=="True" else None; K("1c",0.6); K("01",0.3) if anyopen()=="True" else None; pic("j3"); show(texts("j4")[18:40]); cr("j3c","j3",(900,480,1700,800),800)
