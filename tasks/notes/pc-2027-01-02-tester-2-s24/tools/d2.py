# the turn with High and None; an own rabbit/deer moved across the view, live
g.run("tp 654 97 -714 0","wait 2"); 
for q_ in ("High","None","High"):
    g.run("set %s %s"%(US,q_),"wait 0.8"); g.run('axis "Mouse X" 1.5 1.5',"wait 0.6"); r.shot("turn-"+q_); g.run("wait 1.2"); show(q_,val(*pr[1:2]))
g.run("tp 654 97 -714 0","spawnanimal deer" if 0 else "wait 0.5","wait 0.5"); an=S.nearest(r,"animalHealth",300); show([(h,[round(v) for v in p]) for h,p in an][:5])
AH=an[0][0]; tree=val("get %s transform.root.name"%AH,"get %s transform.parent.name"%AH,"get %s name"%AH); show(tree)
def across(name,cam,n=8,step=0.5,d=7,h=0.3):
    """moves the own animal across the view, d metres ahead (north) of cam, a step a frame; the picture on the way"""
    L_=[]
    for i in range(n): L_+=["set %s transform.position %.2f,%.2f,%.2f"%(AH,cam[0]-n*step/2+i*step,cam[1]+h,cam[2]+d)]
    k=n*3//4; f=r.folder/(name+".png"); q=g.run(*L_[:k],"shot %s"%f if 0 else L_[k-1],*[],errors_ok=True); r.shot(name) if 0 else None
    return q
show([q.error for q in across("x",(654,96,-714))][:3],val("get %s transform.position"%AH,"call camera WorldToViewportPoint 654,96.5,-707"))
sheet("t1",["turn-High","turn-None"],2,".png"); i=Image.open(r.folder/"t1.jpg"); i.thumbnail((1700,600)); i.save(r.folder/"q.jpg",quality=85)
