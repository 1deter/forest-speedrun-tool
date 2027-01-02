R31=r.shared("31_far_things"); BARE=R31.BARE
def picks(m_=40):
    o={}
    for l in g.run("type PickUp %g max=200"%m_,errors_ok=True)[0].lines:
        q=re.match(r"\s*(#-?\d+)\s+(.+)",l); a=S.PLACE.search(l)
        if q and a: o[q.group(1)]=(q.group(2)[:70],tuple(float(v) for v in a.groups()))
    return o
def cmpp(tag,a,c):
    near=lambda p_,d:min([(round(sum((u-v)**2 for u,v in zip(p_,w_[1]))**.5,2),w_[0][:30]) for w_ in d.values()] or [(99,"")])
    show(tag,len(a),"->",len(c),"gone:",[(a[h],near(a[h][1],c)) for h in a if h not in c][:8],"new:",[(c[h],near(c[h][1],a)) for h in c if h not in a][:8],"moved:",[(a[h][0][:30],near(a[h][1],{h:c[h]})[0]) for h in a if h in c and near(a[h][1],{h:c[h]})[0]>0.1][:8])
def loose(a): return sorted((re.sub(r"\(Clone\)\d*|Pooling/|\s+\(.*","",v[0])[-38:],tuple(round(q,1) for q in v[1])) for v in a.values())
x.calm(r); H=R31.MEADOW; M=(830.3,96.3,-700.3)
there=lambda L,p_: [q for q in L if sum((u-v)**2 for u,v in zip(p_,q[1]))<0.3]
g.run(R31.at(H),"wait 10"); h=[q for q in S.nearest(r,"PickUp",40,"arigold") if there([("",q[1])],M)][0][0]
g.run(*S.before_it(M,1,60),"wait 1.5","call %s PickUp.GrabEnter"%h,"wait 0.3","hold Take 1.2","wait 1.6",errors_ok=True); g.run(R31.at(H),"wait 10")
L0=loose(picks()); show("10 s after the take",len(L0),"marigold",there(L0,M))
g.run(R31.at(R31.PLAIN),"wait 6",R31.at(H),"wait 10"); L1=loose(picks()); show("no replay, 830 m off and back: marigold",there(L1,M),"missing",[q for q in L0 if q not in L1],"new",[q for q in L1 if q not in L0])
mk=S.show(r,BARE); g.run("call %s._clock.TogglePause"%S.runner(r),"wait 5"); S.over(r,mk); g.run("wait 10"); L2=loose(picks()); show("after ESC: marigold",there(L2,M),"missing",[q for q in L1 if q not in L2],"new",[q for q in L2 if q not in L1])
g.run(R31.at(R31.PLAIN),"wait 6",R31.at(H),"wait 10"); L3=loose(picks()); show("830 m off and back after it: marigold",there(L3,M),"missing",[q for q in L2 if q not in L3],"new",[q for q in L3 if q not in L2])
