# steps 7 and 6: a pot dropped beside the fire, another on it, captured, RESTART; and all pickups within 4 m before and after step 1's case
def near_(): 
    o=[]
    for l in g.run("type PickUp 60 all max=120",errors_ok=True)[0].lines:
        a=S.PLACE.search(l)
        if a and ((float(a.group(1))-FA[0])**2+(float(a.group(3))-FA[1])**2)**.5<4: o.append(re.sub(r"\s+"," ",l.strip())[:100])
    return o
def prep(r):
    litfire(); E_=r.shared("side_by_side"); g.run(E_.add(142,2),*BB.look_at(*FA,back=5),"call %s Inventory.FakeDrop 142 null"%LP,"wait 2"); show("dropped",near_())
    put_pot(); ingredient(); g.run("wait 1",R33.home(r)); show("at the capture",near_(),clock_()); return []
R33.food_state(r,"e2e-t2860-two",prep); round_("RESTART","e2e-t2860-two",wait=0); g.run("wait 1.5"); show("after",near_()); move_(); view_(2.6,50); pic("s7")
# step 6: what else lies at the fire after a RESTART and in a replay, two things in the own pot
BB.clean(r); litfire(); put_pot(); ingredient(); g.run("wait 1"); ingredient(True); show("6: before",near_()); again_(SPOT); g.run("wait 2"); show("6: RESTART",near_(),"own",len(pots()))
move_(); put_pot(); ingredient(); g.run("wait 1"); ingredient(True); show("6: on again",clock_()); S.show(r,SPOT); g.run("wait 2"); show("6: in the replay",near_()); x.leave(r); g.run("wait 1"); show("6: after ESC",near_(),len(pots()))
