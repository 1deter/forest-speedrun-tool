from ob import *
V="#-24772"; L="static:TheForest.Utils.LocalPlayer "
i=re.search(r"(\d+)\s+\(Int32",R("get %s InventoryItemView._itemId"%V)[0].lines[0]).group(1); print("item",i)
R("set static:Cheats NoEnemies true",probe("Stand",650,-693,0),"wait 1"); print(said(R("call %sInventory.AddItem %s 1 true false null"%(L,i))[0]))
R("press Inventory","wait 1.5"); print([l[:120] for l in R("find AxeCrafted_Inv 9000 all max=2")[0].lines])
R("call %s InventoryItemView.OnMouseEnterCollider"%V,"wait .5","shot v1","call %s InventoryItemView.OnMouseExitCollider"%V,"press Inventory","wait 1.5")
R("press SurvivalBook","wait 2.5","shot v2"); l=R("type SurvivalBookSwitchPage 9000 all max=400")[0].lines; Path(D+"out/pages.txt").write_text("\n".join(l),encoding="utf-8"); print(len(l)); print(sorted(set(x.split("/")[-1].split("(")[0].strip() for x in l))[:80])
sheet(["v1","v2"],2,"v.jpg")
