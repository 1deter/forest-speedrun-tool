import lib; from lib import *
IDX={29:12,83:29}
V="Inventory._inventoryItemViewsCache[%d].Value[%d]"; LP="static:TheForest.Utils.LocalPlayer"
def handles_(id,n):
    out=[]
    return ["get %s %s.%s"%(LP,V%(IDX[id],k),"Properties.ActiveBonus") for k in range(n)]
def bonus(id,n=5):
    r=G.run(*handles_(id,n),"call %s Inventory.AmountOf %d false"%(LP,id),errors_ok=True)
    return [(b.lines or [b.error])[0].split(" = ")[-1].split(" (")[0].split("returned ")[-1].strip() for b in r]
if __name__=="__main__": print("bombs",bonus(29)); print("arrows",bonus(83,8))
