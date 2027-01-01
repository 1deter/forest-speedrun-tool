t0=time.time(); BB.clean(r); g.run("tp %.1f %.1f %.1f 270"%(q[0]+40,q[1]+8,q[2]+40),"wait 2")
def go(t): g.run("set %s._clock.T %.3f"%(RC,t),"set %s._camSnap true"%RC)
S.show(r,BSID); S.view(r,"FirstPerson"); w=max(0,t1-5.2)
for ix,sec,n in ((2,10.4,"half"),(4,2.6,"double")):
    g.run("set %s._clock.SpeedIndex %d"%(RC,ix)); go(w+1.9); tog(); g.run("wait %.1f"%(sec*0.63+1.5)); S.hold(r); r.shot("v-"+n); show(n,g.run("get %s._clock.Speed"%RC)[0].lines,"T",clock(),bend())
g.run("set %s._clock.SpeedIndex 3"%RC)
# paused while he still walks inside the bush, and back in by single frames from before it
for h in (1.5,0.9): go(t1-4.5); tog(); g.run("wait %.1f"%(4.5-h-0.35)); S.hold(r); g.run("wait 2"); r.shot("v-walk%g"%h); show("held walking, T",clock(),bend())
show("s",round(time.time()-t0))
