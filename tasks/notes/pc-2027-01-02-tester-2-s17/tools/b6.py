SID="tst-caps3"; CP=[(-399.7,130.8,1388.4),(-399.9,128.0,1415.1)]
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
out=S.film(r,SID,[(1.5,lambda r,o:g.run("tp -398 132 1400 0","wait 3"),None),(0,take("capB",CP[1]),None)],state=None)
WL=re.compile(r"Replay world: the run changed[^\r\n]*|[^\r\n]*(?:Views that hold more|Another item's scene object)[^\r\n]*")
g.run("release all","tp -382.9 131 1415 270","wait 5"); show("own caps near",S.nearest(r,"PickUp",40,"libertycap"),[q.strip()[:120] for q in g.run("type LOD_Base 40 max=400",errors_ok=True)[0].lines if "LibertyCap" in q])
mk=S.show(r,SID); show("m17",WL.findall(r.said(mk))); S.view(r,"FirstPerson")

WS="%s._world"%S.runner(r)
def lives(t): show(t,"at",g.run("get player Transform.position")[0].lines[0][-40:],[(" ".join(q.lines) if not q.error else q.error)[:170] for q in g.run("get %s._missing.Count"%WS,"get %s._placed.Count"%WS,*["get %s._actors[%d].Live"%(WS,k) for k in range(3)],errors_ok=True)])
lives("at the start")
for n in ("capB-stands","capB-gone","capB-stands"): g.run(*S.stand(r,out["at"][n]["t"]),"wait 1.5"); r.shot("nos-"+n); lives(n)
S.over(r,mk); show(errs(mk)[:4])
