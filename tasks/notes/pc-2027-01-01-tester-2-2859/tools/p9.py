b("get %s Inventory.RightHand._itemId"%LP)
g.run("call %s Inventory.StashLeftHand"%LP,"call %s Inventory.StashEquipedWeapon false"%LP,"wait 2",errors_ok=True); b("get %s Inventory.RightHand._itemId"%LP,"type touchBendingPlayerListener 4")
g.run("tp 456.7 77.2 109.6 270","wait 8","axis Vertical 1 0.3","wait 0.8","axis Vertical 1 0.9"); 
q=g.run(*(["get #-1008896 touchBendingCollisionGS.touched","get #-1008896 touchBendingCollisionGS.doubletouched","get player Transform.position","wait 0.02"]*30),errors_ok=True); last=None
for i in range(0,len(q),4):
    v=(S.value(q[i]),S.value(q[i+1]))
    if v!=last: show(v,S.value(q[i+2])); last=v
g.run("wait 1","release all"); bends("sapling, empty hands"); b("type touchBendingPlayerListener 4")
