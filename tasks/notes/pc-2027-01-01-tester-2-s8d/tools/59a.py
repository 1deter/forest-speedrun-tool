# the own stew's clock: a second thing in at about 22 s of the pot's age, a replay, ESC: how long after that thing is it done (30 s of the game's own time)
t0=time.time(); SQ="e2e-r33-stew"; now=lambda: S.number(g.run(R33.NOW)[0])
def stat_():
    c=BB.of(r,"Cook",*FA)[0][0]; q=g.run("get %s Cook.CurrentStatus"%c,R33.NOW,"call %s Cook.IsInvoking CookMe"%c,"get %s Cook._startTime"%c,"get %s Cook._doneTime"%c,errors_ok=True)
    return S.value(q[0]),round(S.number(q[1]),1),"CookMe to come" if "returned True" in " ".join(q[2].lines) else "none to come",S.value(q[3]),S.value(q[4])
WATCH_=globals().get("WATCH_",True)
def go_(watch):
    R33.again(r,"e2e-r33-food-pot2"); view_(); g.run("wait 14"); ingredient(True); a=now(); show("WATCH" if watch else "plain","second in",stat_()); 
    if watch:
        n0=now(); mk=S.show(r,SQ); n1=now(); g.run("wait 5"); n2=now(); x.leave(r); n3=now(); show("game's time: WATCH begins +%.1f, paused 5 s +%.1f, ESC +%.1f"%(n1-n0,n2-n1,n3-n2)); show("after ESC",stat_(),errs(mk)[:2])
    end=time.time()+40
    while time.time()<end and stat_()[0]=="Cooking": g.run("wait 0.5")
    show("done",round(now()-a,1),"s of the game's time after the second thing",stat_()[0])
go_(False); show("s",round(time.time()-t0))
