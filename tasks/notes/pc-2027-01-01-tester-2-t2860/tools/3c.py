# step 3c: 62 s after the last thing, Cooked: captured, RESTART, then a Full load with the first frames read
CK="e2e-t2860-cooked"; PT="Cooking_WaterPot(Clone)"
def prep(r): litfire(); put_pot(); ingredient(); g.run("wait 1"); ingredient(True); g.run("wait 61",R33.home(r),timeout=120); show("before the capture",clock_()); return []
def frames(tag,sid):
    mk=r.mark(); q=g.run("restart "+sid,*[R33.NOW,"get %s Cook._startTime"%PT,"get %s Cook._doneTime"%PT,"get %s Cook.CurrentStatus"%PT]*12,errors_ok=True,timeout=300)[1:]
    o=[[("ERR" if z.error else S.value(z))[:8] for z in q[i:i+4]] for i in range(0,len(q),4)]; u=[]
    for z in o:
        if not u or z[1:]!=u[-1][1:]: u.append(z)
    show(tag,"now, start, done, status, each change in the first 48 frames",u); g.run("wait 5"); show(tag,"+5",clock_(),"lying",lying(),said_(mk))
R33.food_state(r,CK,prep); show(food_line(CK)); frames("RESTART",CK); frames("FULL",full_of(CK)); BB.clean(r); frames("RESTART from a world without the pot",CK); move_(); view_(); pic("s3c")
