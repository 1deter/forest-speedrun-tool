# T-2152 the raft's repair, the game's own Repair() (piece 5's change did not reach the step: step() loads the round anew)
r.step="5a-7"; old=BB.call; o2={}; M.built=lambda r: BB; M.RAFT="e2e-5b-raft"
def call(r,kind,x,z,method,*a,within=5):
    if method!="RespawnBuilding": return old(r,kind,x,z,method,*a,within=within)
    h=BB.of(r,kind,x,z,within)[0][0]; q=BB.through(r,o2,"raft-repair",(x,z),7,["call %s BuildingHealth.Repair"%h],24,0.08); show("Repair",[l for z_ in q for l in z_.lines][:2],[z_.error for z_ in q]); return True
BB.call=call
try: M.raft(r)
finally: BB.call=old
mk=S.show(r,M.RAFT); BB.never_missing(r,o2,"raft-repair","the raft repaired"); S.over(r,mk)
