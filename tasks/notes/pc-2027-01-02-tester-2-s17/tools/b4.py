SID="tst-caps2"; CP=[(-399.7,130.8,1388.4),(-399.9,128.0,1415.1)]
def capn(d=6): return S.nearest(r,"PickUp",d,"libertycap")
def take(name,at):
    def act(r,out):
        for back,pitch in ((1,60),(1.6,45),(0.6,75),(1.4,45)):
            g.run(*S.before_it(at,back,pitch),"wait 1.5"); n=[q for q in capn() if e2e.dist(q[1],at)<1.5]
            if n and S.value(g.run("get %s PickUp._myPickUp.activeInHierarchy"%n[0][0],errors_ok=True)[0])=="True": break
        else: show(name,"no prompt")
        S.moment(r,out,name+"-stands"); g.run("hold Take 1.2","wait 1.6",errors_ok=True); left=[q for q in capn() if e2e.dist(q[1],at)<1.5]
        S.moment(r,out,name+"-gone"); show(name,"before",len(n),"after",len(left))
    return act
out=S.film(r,SID,[(1.5,lambda r,o:g.run("tp -398 132 1400 0","wait 3"),None),(0,take("capA",CP[0]),None),(0,take("capB",CP[1]),None)],state={"hands":True})
WL=re.compile(r"Replay world: the run changed[^\r\n]*|[^\r\n]*(?:Views that hold more|Another item's scene object)[^\r\n]*")
g.run("restart "+SID,"wait 1","axis Vertical 1 0.2","wait 0.3","release all",timeout=300); g.run("tp -382.7 133 1388.4 270","wait 4")
def read_lod():
    o=[q.strip()[:170] for q in g.run("type LOD_Base 60 max=400",errors_ok=True)[0].lines if "ushroom" in q or "iberty" in q]; show("LOD objects",len(o),o[:5]); return [q.split()[0] for q in o[:2]]
L_=read_lod()
for h in L_: show([(" ".join(q.lines) if not q.error else q.error)[:230] for q in g.run("get %s LOD_Base.High"%h,"get %s LOD_Base.CurrentLodTransform"%h,"get %s LOD_Base.High.transform.childCount"%h,errors_ok=True)])
mk=S.show(r,SID); show("m17",WL.findall(r.said(mk))); S.view(r,"FirstPerson")
for n in ("capA-stands","capA-gone","capB-stands","capB-gone"): g.run(*S.stand(r,out["at"][n]["t"]),"wait 0.4"); r.shot("m17-"+n)
S.over(r,mk); show(errs(mk)[:4])
