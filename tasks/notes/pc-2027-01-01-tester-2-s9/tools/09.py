g.run(S.add(123,1),S.add(109,1),"call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory","wait 1.5"); r.shot("bag")
b("members InventoryItemView"); b("type InventoryItemView 9000 max=3")
q=g.run("type InventoryItemView 9000 max=400",errors_ok=True)[0].lines; show(len(q),[l.strip()[:120] for l in q if re.search("soda|meat|medic|berr|mushroom|snack|choc|aloe",l,re.I)][:12])
g.run("call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory","wait 1")
