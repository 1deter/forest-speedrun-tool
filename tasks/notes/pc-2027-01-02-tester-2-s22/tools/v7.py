mk7=r.mark(); IN=lambda: g.get(LP,"IsInCaves")=="True"
def face(want):
    k=None
    for i in range(6):
        a=C.facing(r)[1]; d=(want-a+180)%360-180
        if abs(d)<3: break
        n=int(max(10,min(600,abs(d)*(k or 5)))); s_=1 if d>0 else -1; r.real("move",0.1,n,s_,0,0.002); g.run("wait 0.4"); b_=C.facing(r)[1]; got_=abs((b_-a+180)%360-180)
        if got_>0.5: k=n/got_
    return C.facing(r)
show("faces",face(104),T_()); g.run("call %s Spikes"%FT); g.run("axis Vertical 1 2.5","wait 2.7"); r.shot("v7-door"); t1=T_(); g.run("press Take","wait 7",timeout=40); show("in the cave",IN(),"Take at",t1,"now",T_()); r.shot("v7-in")
show([l.split("] ",1)[-1][:200] for l in r.said(mk7).splitlines() if re.search(r"\] (Load timing|Spikes)",l)],g.run("call %s Spikes"%FT)[0].lines[-1][:500],errs(mk7))
