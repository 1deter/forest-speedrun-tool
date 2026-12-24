from h import *
p=os.path.getsize(q.LOG); R(["newrun e2e-new-game"],60); t0=time.time()
while time.time()-t0<45 and not log(p,r"attempt \d+ started|refused"): time.sleep(.4)
time.sleep(2); R(["set player Transform.position 604.8,70.2,939.4","wait 3"]); print("%.0f s"%(time.time()-t0),P(),R(["get static:TheForest.Utils.LocalPlayer Inventory._craftingCog.Ingredients.Count"])[-80:]); S("s2",w=900)
print(R(["call static:TheForest.Utils.LocalPlayer Inventory.InventoryItemViewsCache.get_Item 89"])[-300:])
