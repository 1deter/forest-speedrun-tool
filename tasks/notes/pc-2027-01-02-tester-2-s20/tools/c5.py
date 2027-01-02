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
x.leave(r) if x.on(r) else None
B_=lambda: [q for q in loose(picks()) if "win" in q[0] and abs(q[1][0]-828.2)<1 and abs(q[1][2]+689.8)<1]
n3=lambda: [q[0][-2:] for q in B_()]
g.run(R31.at(H),"wait 9"); show("berries of the bush, now",n3())
for i in range(2): g.run(R31.at(R31.PLAIN),"wait 5",R31.at(H),"wait 7"); show("off and back, no replay",i,n3())
for i in range(3): mk=S.show(r,BARE); g.run("call %s._clock.TogglePause"%S.runner(r),"wait 3"); x.leave(r); g.run("wait 6"); show("after WATCH and ESC",i,n3())
