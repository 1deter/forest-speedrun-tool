from s3r import *
print(own(state("x1"))); IV="static:LocalPlayer"
q=R("press Inventory 5","wait 1.8","get %s Inventory._craftingCog._ingredients.Count"%IV,"call %s Inventory._craftingCog.Add 57 1 null"%IV,"wait .3","call %s Inventory._craftingCog.Add 53 1 null"%IV,"wait .3","call %s Inventory._craftingCog.Add 54 1 null"%IV,"wait .6","get %s Inventory._craftingCog._ingredients"%IV,"get %s Inventory._craftingCog.CanCraft"%IV,"get %s Inventory._craftingCog._validRecipe"%IV,"call %s Inventory.AmountOf 87 false"%IV,"call %s Inventory.HasOwned 87"%IV,"call %s Inventory.GetMaxAmountOf 87"%IV,"call %s Inventory._craftingCog.CheckForValidRecipe"%IV,"get %s Inventory._craftingCog._validRecipe"%IV,"get %s Inventory._craftingCog.CanCraft"%IV,"wait .3","shot x1","press Inventory 5","wait 1")
for b in q: b.lines and print(b.cmd[-60:],b.lines[:7],b.error)
for b in q: b.error and print("ERR",b.cmd[-60:],b.error)
