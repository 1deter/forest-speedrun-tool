from s3r import *
z(H+"Foods 580 943.78",show=True)
IV="static:LocalPlayer"
for b in R("get %s Inventory._craftingCog.CanCraft"%IV,"get %s Inventory._craftingCog._validRecipe._productItemID"%IV,"call static:TheForest.Items.ItemDatabase ItemIdByName AxeCrafted","call static:TheForest.Items.ItemDatabase ItemIdByName CraftedAxe"): print(b.cmd,b.lines[:2],b.error)
