import sys
from wk import *
o=val(q(["type WeaponRackSlot 80","type MultiItemRack 90","type Cook 90","type GardenDirtPile 90"]))
A=["get %s WeaponRackSlot._storedItemGO"%h for h in re.findall(r"(#-?\d+)\s+WeaponRack\S+/Slot",o)]
print(re.findall(r"(\S*(?:Dry_|DirtPile)\S*)",o)); wk("kr",sys.argv[1],A=A,cols=6,w=330,extra=(0.6,))
print(re.findall(r"(\S*(?:Dry_|DirtPile)\S*)",val(q(["type Cook 90","type GardenDirtPile 90"]))))
