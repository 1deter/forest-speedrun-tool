# T-2152 the raft's repair: Repair() gives the health back and puts the logs anew (IL); round 38 called only its second half
r.step="5a-3"; old=BB.call
def call(r,kind,x,z,method,*a,within=5): return old(r,kind,x,z,"Repair" if method=="RespawnBuilding" else method,*a,within=within)
BB.call=call
try: step("38_hit_broken","3")
finally: BB.call=old
