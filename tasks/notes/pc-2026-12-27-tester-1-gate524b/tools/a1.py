exec(open("C:/ForestCopies/t91/c.py").read())
t=e2e.Context(g,e2e.Log(),None); e2e.load_slot(t,5)
run("set %s %s._asked.Value true"%(e2e.PLUGIN,g.mod("upload")),"set static:Cheats GodMode true","set static:Cheats NoEnemies true","wait 1"); shot("L0")
at=(120.95,-121.31,-156.98)
run("tp %.2f %.2f %.2f 270"%(at[0]+1.5,-119.7,at[2]+.1),*tilt(45),"wait 5"); 
run("call %s Inventory.AddItem 80 1 true false null"%ME,"call %s Inventory.Equip 80 false"%ME,"wait 2","press Lighter","wait 2.5"); shot("L1")
print("hand",run("get %s Inventory.RightHand._itemId"%ME)[0].lines,crates(at))
