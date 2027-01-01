# T-2296 9's rest: RESTART after the rack's food was done
t0=time.time(); RB=R33.B; BB.clean(r)
def hang(r): BB.must(r,"DryingRackLite",*RB); R33.put_on(r,RB,"DryingRack"); g.run("wait 2",R33.home(r)); return []
SR="e2e-r33-food-rack"
if not S.lib(r).files(r).in_list(r,SR): R33.food_state(r,SR,hang)
else: R33.again(r,SR)
f=R33.foods(r,RB); h=BB.of(r,"Cook",*RB,3)[0][0]; show("on the rack",f,[S.value(v) for v in g.run("get %s Cook._cookDuration"%h,"get %s Cook._overcookDuration"%h,"get %s Cook._startTime"%h,errors_ok=True) if not v.error])
