b("find Pot_1_PickUP","type Rigidbody 6 all max=10","type Transform 1 all max=3","get %s Transform.position"%LP)
for n in ("Pot_1_PickUP_Dynamic(Clone)","Pot_1_PickUP_Dynamic"): b("get %s Transform.position"%n)
b("call %s Inventory.AmountOf 142 false"%LP)
