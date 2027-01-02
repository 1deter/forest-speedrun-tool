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
H=R31.MEADOW; M=(830.3,96.3,-700.3)
there=lambda L,p_: [q for q in L if sum((u-v)**2 for u,v in zip(p_,q[1]))<0.3]
def take(p_,w_):
    h=[q for q in S.nearest(r,"PickUp",40,w_) if there([("",q[1])],p_)]
    if not h: show("not there",w_,p_); return
    g.run(*S.before_it(p_,1,60),"wait 1.2","call %s PickUp.GrabEnter"%h[0][0],"wait 0.3","hold Take 1.2","wait 1.4",errors_ok=True)
BI=[i for i in ids("twinberry|twin berry|marigold").items()]; show(BI)
def bag(): return [(k,S.value(g.run("call static:TheForest.Utils.LocalPlayer Inventory.AmountOf %s false"%v,errors_ok=True)[0])) for k,v in BI]
berr=lambda: [q for q in loose(picks()) if "win" in q[0]]
g.run(R31.at(H),"wait 9"); q0=berr(); show("before",len(q0),bag())
mk=S.show(r,BARE); g.run("call %s._clock.TogglePause"%S.runner(r),"wait 3"); x.leave(r); q1=berr(); show("just after ESC: berries gone",[q for q in q0 if q not in q1],bag())
take(M,"arigold"); q2=berr(); show("after the take",[q for q in q1 if q not in q2],"marigold",there(loose(picks()),M),bag(),"at",x.here(r))
g.run(R31.at(H),"wait 8"); q3=berr(); show("8 s later",[q for q in q0 if q not in q3],bag())
S.show(r,BARE); g.run("call %s._clock.TogglePause"%S.runner(r),"wait 3"); x.leave(r); g.run("wait 8"); q4=berr(); show("after WATCH again",[q for q in q3 if q not in q4],bag())
