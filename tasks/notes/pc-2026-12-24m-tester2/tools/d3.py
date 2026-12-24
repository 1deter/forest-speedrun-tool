from z import *
dll(); capstart("zzm"); bag(tag="start's"); recm()
# the watcher's bag: 1 x 123 nearly fresh, 207 x 2 five minutes old
R("call static:TheForest.Utils.LocalPlayer Inventory.RemoveItem 123 1 true false","call static:TheForest.Utils.LocalPlayer Inventory.RemoveItem 207 1 true false","wait .5"); z("call static:Mt2 Older 207 9 300"); bag(tag="own")
