from wt import *
def g(l): print("%-20s view %s held %s cursor %s"%(l,G("%s Inventory.CurrentView"%LP),re.findall(r"\] (\d+)",R([q.HELD])),G("static:TheForest.Utils.Input mousePosition")))
# move the inventory's own cursor onto the axe and click
g("before")
def rel(n,dx,dy):
    for _ in range(n): I.mouse(dx,dy,0,1); time.sleep(.015)
front(); rel(26,12,0); rel(16,0,16); time.sleep(.4); g("moved"); S("iv-m",w=960)
