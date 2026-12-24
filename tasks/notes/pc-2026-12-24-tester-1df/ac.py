from h import *
LP="static:TheForest.Utils.LocalPlayer"; I_="call %s Inventory."%LP; C="call %s Inventory._craftingCog."%LP
p=os.path.getsize(q.LOG)
def craft(ids):
    t=R([I_+"AddItem %d 1 true false null"%i for i in ids]+["wait .3"]+[C+"Add %d 1 null"%i for i in ids]+[C+"CheckForValidRecipe","get %s Inventory._craftingCog.CanCraft"%LP]); print("craft",re.findall(r"CanCraft = (\w+)",t))
    print(re.findall(r".*rror.*",R([C+"DoCraft","wait 1.2",C+"IngredientCleanUp","wait .4"]))[:3])
craft((57,53,54)); craft((31,91,37,41,280))
R([I_+"AddItem 89 1 true false null","wait .3"]); h=re.findall(r"(#-\d+) 'choc",R([I_+"InventoryItemViewsCache.get_Item 89"]))
print("eat",re.findall(r".*rror.*",R(["call %s InventoryItemView.UseEdible"%h[0],"wait 1"])))
R(["axis Vertical -1 1.5","wait 1.6","call %s Create.CreateBuilding LeafShelter"%LP,"wait .8"]); S("s3",w=900); R(["press Build","wait 1"])
gs=re.findall(r"^(#-?\d+)\s+(\S.*?)\s+\(",R(["type Craft_Structure 40"]),re.M); print(gs[:3])
if gs: print(R(["call %s Craft_Structure.Build"%gs[0][0],"wait 1"])[-160:])
dc=re.findall(r"^(#-?\d+)",R(["find DebugConsole 5000 all"]),re.M)[:1]; print(dc)
t=R(["set static:Cheats NoEnemies false"]+["call %s DebugConsole._spawnmutant %s"%(dc[0],k) for k in ("male","armsy","virginia","fat","baby")]+["wait 5"]); print(re.findall(r".*rror.*",t)[:3])
print(re.findall(r"^(#-?\d+.*)",R(["type EnemyHealth 80","get static:TheForest.Utils.Scene MutantControler.activeCannibals.Count"]),re.M)[:9])
print("\n".join(x[:200] for x in log(p,r"xception|flagged|refused|Game event|Run ")))
