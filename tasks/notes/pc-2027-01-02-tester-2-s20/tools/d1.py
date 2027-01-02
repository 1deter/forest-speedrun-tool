R31=r.shared("31_far_things"); BARE=R31.BARE
st=lambda: {tuple(round(v,1) for v in p_):h for h,p_ in S.nearest(r,"PickUp",40,"Stick")}
x.calm(r); g.run(R31.at(R31.PLAIN),"wait 9"); a=st(); show("sticks",len(a))
for p_ in sorted(a,key=lambda q:(q[0]-448)**2+(q[2]-109)**2)[:4]:
    g.run(*S.before_it(p_,1,60),"wait 1.2","call %s PickUp.GrabEnter"%a[p_],"wait 0.3","hold Take 1.2","wait 1.4",R31.at(R31.PLAIN),"wait 5",errors_ok=True); c=st()
    if p_ not in c: break
show("taken",p_,p_ not in c,"left",len(c),"others gone",[q for q in a if q not in c and q!=p_])
g.run("wait 5"); c=st()
for i in range(2):
    mk=S.show(r,BARE); g.run("call %s._clock.TogglePause"%S.runner(r),"wait 4"); S.over(r,mk); g.run("wait 5"); e_=st(); show("WATCH",i,"5 s after ESC: taken one back",p_ in e_,"gone",[q for q in c if q not in e_],"new",[q for q in e_ if q not in c])
