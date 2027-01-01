# the stew's clock, read each 4 s: a fresh pot by hand, no RESTART; WATCH_ = with a replay 8 s after the second thing
SQ="e2e-r33-stew"
def rd_(c):
    q=g.run(R33.NOW,"get %s Cook._startTime"%c,"get %s Cook._doneTime"%c,"get %s Cook._cookDuration"%c,"get %s Cook.CurrentStatus"%c,"call %s Cook.IsInvoking CookMe"%c,errors_ok=True); v=[S.value(w) for w in q[:5]]
    return [round(float(w),1) for w in v[:4]]+[v[4],"returned True" in " ".join(q[5].lines)]
def fresh_(watch):
    BB.clean(r); BB.must(r,"Fire",*FA); BB.light(r,*FA); put_pot(); c=potinfo()[0][1]; ingredient(); show("one in",rd_(c)); g.run("wait 6"); ingredient(True); a=rd_(c); show("two in",a); g.run("wait 8"); k=0
    if watch: z=rd_(c); mk=S.show(r,SQ); g.run("wait 3"); i=rd_(c); x.leave(r); e=rd_(c); show("before WATCH",z,"in it",i,"after ESC",e); k=e[0]-z[0]
    end=time.time()+45
    while time.time()<end and rd_(c)[5]: g.run("wait 1")
    d=rd_(c); show("WATCH" if watch else "plain","done",round(d[0]-a[0],1),"s after the second thing, of it round the replay",round(k,1),d)
fresh_(False)
