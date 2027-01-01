# T-2860 step 7, the pot within 1.5 m of the fire; x dist = how far he stands from the fire as he drops it
t0=time.time(); x.leave(r); x.calm(r)
_ff={}
def FF():
    if 'a' not in _ff: _ff['a']=BB.of(r,'Fire2',*FA)[0][1]
    return _ff['a']      # where the fire really stands, not where it was ordered
def at_(): 
    o=[]
    for l in g.run("type PickUp 60 all max=120",errors_ok=True)[0].lines:
        a=S.PLACE.search(l)
        if a and "Pot" in l: o.append((round(((float(a.group(1))-FF()[0])**2+(float(a.group(3))-FF()[2])**2)**.5,2),tuple(float(v) for v in a.groups())))
    return sorted(o)[:4]
def prep(r):
    litfire(); E_=r.shared("side_by_side"); show("fire",BB.of(r,"Fire2",*FA),"before",at_())
    for dx,z in ((0.7,-706.3),(0.9,-706.0),(-0.8,-706.2),(0.5,-706.6)):
        g.run(E_.add(142,2),*BB.look_at(FA[0]+dx,FA[1],back=FA[1]-z),"call %s Inventory.FakeDrop 142 null"%LP,"wait 2"); w_=at_(); show("dropped from",dx,z,"metres from the fire",w_)
        if w_ and w_[0][0]<1.4: break
    put_pot(); ingredient(); g.run("wait 1",R33.home(r)); show("at the capture",at_(),"on the fire",len(pots())); return []
for i in (1,2,3):
    mk=again_("e2e-2875-pot3"); g.run("wait 1.5"); show("RESTART",i,at_(),"on the fire",len(pots()),said_(mk)); move_(); view_(2.6,50); pic("q-%d"%i)
show(round(time.time()-t0))
