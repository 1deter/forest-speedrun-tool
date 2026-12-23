from bb0 import *
R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","set static:TheForestAtmosphere Instance.TimeOfDay 60","tp 640 95.3 -715 0"])
place("LogHolder","640 95.3 -715 0",True); S("c0",w=900)
place("TrapDeadfall","630 95.3 -715 0",True); S("c1",w=900)
place("LeafShelter","620 95.3 -715 0",True); S("c2",w=900)
place("Shelter","660 95.3 -715 0"); S("c3",w=900)
print([ (a,objs(a,60)) for a in ("LogHolder","trapTrigger","BuildingHealth")])
