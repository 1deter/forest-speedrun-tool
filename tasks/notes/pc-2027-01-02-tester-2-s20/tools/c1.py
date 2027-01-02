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
x.calm(r); f0=x.first(r)
for tag,home in (("meadow",R31.MEADOW),("round's place",(f0.X,f0.Y,f0.Z))):
    g.run(R31.at(home),"wait 9"); a=picks(); g.run("wait 9"); c=picks(); cmpp(tag+", control 9 s",a,c)
    mk=S.show(r,BARE); g.run("call %s._clock.TogglePause"%S.runner(r),"wait 4"); S.over(r,mk); g.run("wait 1"); d=picks(); cmpp(tag+", 1 s after ESC",c,d); g.run("wait 9"); e_=picks(); cmpp(tag+", 10 s after ESC",c,e_)
